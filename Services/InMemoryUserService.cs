using System.Collections.Concurrent;
using UserManagementWebApi.Contracts;
using UserManagementWebApi.Models;

namespace UserManagementWebApi.Services
{
    public class InMemoryUserService : IUserService
    {
        private readonly ConcurrentDictionary<int, User> _users = new();
        private readonly HashSet<string> _emails = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _writeLock = new();
        private volatile IReadOnlyList<User> _snapshot = Array.Empty<User>();
        private int _nextId;

        public InMemoryUserService()
        {
            Create(
                new UpsertUserRequest
                {
                    FirstName = "Aung",
                    LastName = "Min",
                    Email = "aung.min@techhive.com",
                    Department = "HR",
                }
            );

            Create(
                new UpsertUserRequest
                {
                    FirstName = "Su",
                    LastName = "Hlaing",
                    Email = "su.hlaing@techhive.com",
                    Department = "IT",
                }
            );
        }

        public IReadOnlyList<User> GetAll()
        {
            return _snapshot;
        }

        public User? GetById(int id)
        {
            return _users.TryGetValue(id, out var user) ? user : null;
        }

        public UserOperationResult Create(UpsertUserRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            lock (_writeLock)
            {
                if (_emails.Contains(request.Email))
                {
                    return UserOperationResult.DuplicateEmail();
                }

                var user = new User
                {
                    Id = ++_nextId,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    Department = request.Department,
                    CreatedAt = DateTime.UtcNow,
                };

                _users[user.Id] = user;
                _emails.Add(user.Email);
                RebuildSnapshot();

                return UserOperationResult.Succeeded(user);
            }
        }

        public UserOperationResult Update(int id, UpsertUserRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            lock (_writeLock)
            {
                if (!_users.TryGetValue(id, out var existing))
                {
                    return UserOperationResult.NotFound();
                }

                var emailChanged = !string.Equals(
                    existing.Email,
                    request.Email,
                    StringComparison.OrdinalIgnoreCase
                );

                if (emailChanged && _emails.Contains(request.Email))
                {
                    return UserOperationResult.DuplicateEmail();
                }

                var updated = new User
                {
                    Id = existing.Id,
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email,
                    Department = request.Department,
                    CreatedAt = existing.CreatedAt,
                };

                _users[id] = updated;

                if (emailChanged)
                {
                    _emails.Remove(existing.Email);
                    _emails.Add(updated.Email);
                }

                RebuildSnapshot();

                return UserOperationResult.Succeeded(updated);
            }
        }

        public bool Delete(int id)
        {
            lock (_writeLock)
            {
                if (!_users.TryRemove(id, out var removed))
                {
                    return false;
                }

                _emails.Remove(removed.Email);
                RebuildSnapshot();

                return true;
            }
        }

        private void RebuildSnapshot()
        {
            _snapshot = _users.Values.OrderBy(user => user.Id).ToArray();
        }
    }
}
