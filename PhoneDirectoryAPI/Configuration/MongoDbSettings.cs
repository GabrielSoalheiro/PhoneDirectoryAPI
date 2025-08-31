using MongoDB.Driver;

namespace PhoneDirectoryAPI.Configuration
{
    public class MongoDbSettings
    {
        public string ConnectionString { get; set; }
        public string DatabaseName { get; set; }
    }
}
