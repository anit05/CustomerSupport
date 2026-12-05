using CustomerSupport.Application.Interfaces.Repositories;
using CustomerSupport.Domain.Entities;
using CustomerSupport.Domain.Enums;
using CustomerSupport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CustomerSupport.Infrastructure.Repositories
{
    public sealed class UserRepository : IUserRepository
    {
        private readonly CustomerSupportDbContext _context;

        public UserRepository(CustomerSupportDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == email);
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Users
                .AnyAsync(x => x.Email == email);
        }

        public async Task<bool> PhoneNumberExistsAsync(string phoneNumber)
        {
            return await _context.Users
                .AnyAsync(x => x.PhoneNumber == phoneNumber);
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<User>> FindSupportExecutivesAsync(
                string name, CancellationToken ct)
        {
            // Search only active Support Executives, not customers or admins.
            return await _context.Users.AsNoTracking()
                .Where(x => x.IsActive && x.RoleId == RoleType.SupportExecutive &&
                    (x.FirstName == name ||
                     x.FirstName + " " + x.LastName == name || x.Email == name))
                .Take(2)
                .ToListAsync(ct);
        }
    }
}

