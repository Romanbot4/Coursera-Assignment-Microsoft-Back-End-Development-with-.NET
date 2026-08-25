using Microsoft.AspNetCore.Mvc;
using UserManagementWebApi.Contracts;
using UserManagementWebApi.Models;
using UserManagementWebApi.Services;

namespace UserManagementWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<User>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<User>> GetUsers()
        {
            try
            {
                var users = _userService.GetAll();
                _logger.LogInformation("Retrieved {Count} users.", users.Count);
                return Ok(users);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to retrieve the user list.");
                return Problem(
                    title: "Unable to retrieve users.",
                    detail: "The user list could not be read.",
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public ActionResult<User> GetUser(int id)
        {
            if (id <= 0)
            {
                return InvalidId(id.ToString());
            }

            try
            {
                var user = _userService.GetById(id);

                if (user is null)
                {
                    _logger.LogWarning("User {UserId} was not found.", id);
                    return UserNotFound(id);
                }

                return Ok(user);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to retrieve user {UserId}.", id);
                return Problem(
                    title: "Unable to retrieve the user.",
                    detail: $"User {id} could not be read.",
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        }

        [HttpGet("{id}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public ActionResult<User> GetUserWithInvalidId(string id) => InvalidId(id);

        [HttpPost]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(User), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public ActionResult<User> CreateUser([FromBody] UpsertUserRequest request)
        {
            if (request is null)
            {
                return Problem(
                    title: "A request body is required.",
                    detail: "Send a JSON object containing firstName, lastName, email and department.",
                    statusCode: StatusCodes.Status400BadRequest
                );
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            try
            {
                var result = _userService.Create(request);

                if (result.Status == UserOperationStatus.DuplicateEmail)
                {
                    _logger.LogWarning(
                        "Create rejected because email {Email} is already in use.",
                        request.Email
                    );
                    return DuplicateEmail(request.Email);
                }

                var created = result.User!;
                _logger.LogInformation("Created user {UserId}.", created.Id);

                return CreatedAtAction(nameof(GetUser), new { id = created.Id }, created);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to create a user.");
                return Problem(
                    title: "Unable to create the user.",
                    detail: "The user could not be saved.",
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        }

        [HttpPut("{id:int}")]
        [Consumes("application/json")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public ActionResult<User> UpdateUser(int id, [FromBody] UpsertUserRequest request)
        {
            if (id <= 0)
            {
                return InvalidId(id.ToString());
            }

            if (request is null)
            {
                return Problem(
                    title: "A request body is required.",
                    detail: "Send a JSON object containing firstName, lastName, email and department.",
                    statusCode: StatusCodes.Status400BadRequest
                );
            }

            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            try
            {
                var result = _userService.Update(id, request);

                if (result.Status == UserOperationStatus.NotFound)
                {
                    _logger.LogWarning("Update failed because user {UserId} was not found.", id);
                    return UserNotFound(id);
                }

                if (result.Status == UserOperationStatus.DuplicateEmail)
                {
                    _logger.LogWarning(
                        "Update rejected because email {Email} is already in use.",
                        request.Email
                    );
                    return DuplicateEmail(request.Email);
                }

                _logger.LogInformation("Updated user {UserId}.", id);
                return Ok(result.User);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to update user {UserId}.", id);
                return Problem(
                    title: "Unable to update the user.",
                    detail: $"User {id} could not be saved.",
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        }

        [HttpPut("{id}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public ActionResult<User> UpdateUserWithInvalidId(string id) => InvalidId(id);

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public IActionResult DeleteUser(int id)
        {
            if (id <= 0)
            {
                return InvalidId(id.ToString());
            }

            try
            {
                if (!_userService.Delete(id))
                {
                    _logger.LogWarning("Delete failed because user {UserId} was not found.", id);
                    return UserNotFound(id);
                }

                _logger.LogInformation("Deleted user {UserId}.", id);
                return NoContent();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to delete user {UserId}.", id);
                return Problem(
                    title: "Unable to delete the user.",
                    detail: $"User {id} could not be removed.",
                    statusCode: StatusCodes.Status500InternalServerError
                );
            }
        }

        [HttpDelete("{id}")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult DeleteUserWithInvalidId(string id) => InvalidId(id);

        private ObjectResult InvalidId(string id) =>
            Problem(
                title: "Invalid user id.",
                detail: $"'{id}' is not a valid user id. Provide a positive whole number.",
                statusCode: StatusCodes.Status400BadRequest
            );

        private ObjectResult UserNotFound(int id) =>
            Problem(
                title: "User not found.",
                detail: $"User with id {id} was not found.",
                statusCode: StatusCodes.Status404NotFound
            );

        private ObjectResult DuplicateEmail(string email) =>
            Problem(
                title: "Duplicate email address.",
                detail: $"A user with email {email} already exists.",
                statusCode: StatusCodes.Status409Conflict
            );
    }
}
