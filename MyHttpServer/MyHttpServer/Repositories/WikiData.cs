using MyHttpServer.Framework.Services;
using MyHttpServer.Models.Wiki;
using MyHttpServer.ORM;

namespace MyHttpServer.Repositories
{
    /// <summary>Набор репозиториев вики. Создаётся один раз на контроллер.</summary>
    public sealed class WikiData
    {
        public IRepository<Article> Articles { get; }
        public IRepository<Character> Characters { get; }
        public IRepository<Weapon> Weapons { get; }
        public IRepository<Room> Rooms { get; }
        public IRepository<Edition> Editions { get; }
        public IRepository<Comment> Comments { get; }
        public IRepository<FeedbackMessage> Feedback { get; }
        public IRepository<SiteUser> Users { get; }

        public WikiData(IOrmContext orm)
        {
            Articles = new Repository<Article>(orm, "articles");
            Characters = new Repository<Character>(orm, "characters");
            Weapons = new Repository<Weapon>(orm, "weapons");
            Rooms = new Repository<Room>(orm, "rooms");
            Editions = new Repository<Edition>(orm, "editions");
            Comments = new Repository<Comment>(orm, "comments");
            Feedback = new Repository<FeedbackMessage>(orm, "feedback");
            Users = new Repository<SiteUser>(orm, "site_users");
        }

        public static WikiData Create() => new(Database.CreateOrm());
    }
}
