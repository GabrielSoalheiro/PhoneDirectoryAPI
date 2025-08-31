using PhoneDirectoryAPI.Models;

namespace PhoneDirectoryAPI.Services
{
    public interface IContactService
    {
        Task<IEnumerable<Contact>> GetAllAsync();
        Task<Contact?> GetByIdAsync(string id);
        Task<Contact> CreateAsync(Contact contact);
        Task<bool> UpdateAsync(string id, Contact contact);
        Task<bool> DeleteAsync(string id);
        Task<bool> ExistsByEmailAsync(string email, string? excludeId = null);
        Task<bool> ExistsByTelefoneAsync(string telefone, string? excludeId = null);
        Task<IEnumerable<Contact>> SearchAsync(string searchTerm);
    }
}
