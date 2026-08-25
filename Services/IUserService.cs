using UserManagementWebApi.Contracts;
using UserManagementWebApi.Models;

namespace UserManagementWebApi.Services
{
    public interface IUserService
    {
        IReadOnlyList<User> GetAll();
        User? GetById(int id);
        UserOperationResult Create(UpsertUserRequest request);
        UserOperationResult Update(int id, UpsertUserRequest request);
        bool Delete(int id);
    }

    public enum UserOperationStatus
    {
        Success,
        NotFound,
        DuplicateEmail,
    }

    public sealed class UserOperationResult
    {
        private UserOperationResult(UserOperationStatus status, User? user)
        {
            Status = status;
            User = user;
        }

        public UserOperationStatus Status { get; }

        public User? User { get; }

        public static UserOperationResult Succeeded(User user) =>
            new(UserOperationStatus.Success, user);

        public static UserOperationResult NotFound() => new(UserOperationStatus.NotFound, null);

        public static UserOperationResult DuplicateEmail() =>
            new(UserOperationStatus.DuplicateEmail, null);
    }
}
