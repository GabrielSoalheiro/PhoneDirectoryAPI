using MongoDB.Driver;
using PhoneDirectoryAPI.Models;

namespace PhoneDirectoryAPI.Services
{
    public class ContactService : IContactService
    {
        private readonly IMongoCollection<Contact> _contacts;

        public ContactService(IMongoDatabase database)
        {
            _contacts = database.GetCollection<Contact>("contatos");
        }

        public async Task<IEnumerable<Contact>> GetAllAsync()
        {
            return await _contacts.Find(FilterDefinition<Contact>.Empty)
                .SortByDescending(c => c.CriadoEm)
                .ToListAsync();
        }

        public async Task<Contact?> GetByIdAsync(string id)
        {
            return await _contacts.Find(x => x.Id == id).FirstOrDefaultAsync();
        }

        public async Task<Contact> CreateAsync(Contact contact)
        {
            contact.CriadoEm = DateTime.UtcNow;
            contact.AtualizadoEm = DateTime.UtcNow;
            await _contacts.InsertOneAsync(contact);
            return contact;
        }

        public async Task<bool> UpdateAsync(string id, Contact contact)
        {
            contact.AtualizadoEm = DateTime.UtcNow;
            var result = await _contacts.ReplaceOneAsync(x => x.Id == id, contact);
            return result.IsAcknowledged && result.ModifiedCount > 0;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _contacts.DeleteOneAsync(x => x.Id == id);
            return result.IsAcknowledged && result.DeletedCount > 0;
        }

        public async Task<bool> ExistsByEmailAsync(string email, string? excludeId = null)
        {
            var filter = Builders<Contact>.Filter.Eq(x => x.Email, email);
            if (!string.IsNullOrEmpty(excludeId))
            {
                filter = Builders<Contact>.Filter.And(filter,
                    Builders<Contact>.Filter.Ne(x => x.Id, excludeId));
            }

            var count = await _contacts.CountDocumentsAsync(filter);
            return count > 0;
        }

        public async Task<bool> ExistsByTelefoneAsync(string telefone, string? excludeId = null)
        {
            var filter = Builders<Contact>.Filter.Eq(x => x.Telefone, telefone);
            if (!string.IsNullOrEmpty(excludeId))
            {
                filter = Builders<Contact>.Filter.And(filter,
                    Builders<Contact>.Filter.Ne(x => x.Id, excludeId));
            }

            var count = await _contacts.CountDocumentsAsync(filter);
            return count > 0;
        }

        public async Task<IEnumerable<Contact>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return new List<Contact>();

            var filter = Builders<Contact>.Filter.Or(
                Builders<Contact>.Filter.Regex(x => x.Nome, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Contact>.Filter.Regex(x => x.Email, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Contact>.Filter.Regex(x => x.Telefone, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i"))
            );

            return await _contacts.Find(filter).ToListAsync();
        }
    }
}