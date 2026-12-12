using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;
using MyHttpServer.Services.Security;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Учётные записи вики:
    ///   GET/POST /account/login      — вход
    ///   GET/POST /account/register   — регистрация
    ///   POST     /account/logout     — выход
    /// </summary>
    [HttpController("account")]
    public class AccountController : SiteControllerBase
    {
        public AccountController() : this(WikiData.Create())
        {
        }

        public AccountController(WikiData data) : base(data)
        {
        }

        [Get("login")]
        public Task<IResponseResult> LoginPage()
        {
            return RenderAsync("Wiki/Login.html", new LoginModel(), "Вход", "login");
        }

        [Post("login")]
        public async Task<IResponseResult> Login(string login, string password)
        {
            string loginValue = (login ?? "").Trim();

            var found = await Data.Users.FindAsync(u => string.Equals(u.Login, loginValue, StringComparison.OrdinalIgnoreCase));
            SiteUser? user = found.FirstOrDefault();

            // Одно и то же сообщение для неверного логина и неверного пароля: так нельзя подбирать логины
            if (user == null || !PasswordHasher.Verify(password ?? "", user.PasswordHash))
            {
                var model = new LoginModel
                {
                    Login = loginValue,
                    Errors = new List<string> { "Неверный логин или пароль." }
                };

                return await RenderAsync("Wiki/Login.html", model, "Вход", "login", status: 401);
            }

            SignIn(user);
            return Redirect(user.Role == Roles.Reader ? "/" : "/admin");
        }

        [Get("register")]
        public Task<IResponseResult> RegisterPage()
        {
            return RenderAsync("Wiki/Register.html", new RegisterModel(), "Регистрация", "register");
        }

        [Post("register")]
        public async Task<IResponseResult> Register(string login, string displayName, string email, string password, string passwordConfirm)
        {
            var model = new RegisterModel
            {
                Login = (login ?? "").Trim(),
                DisplayName = (displayName ?? "").Trim(),
                Email = (email ?? "").Trim()
            };

            password ??= "";

            if (!FieldValidator.IsMatch(model.Login, SiteUser.LoginPattern))
                model.Errors.Add(SiteUser.LoginMessage);

            if (!FieldValidator.IsMatch(model.DisplayName, Comment.NamePattern))
                model.Errors.Add(Comment.NameMessage);

            if (!FieldValidator.IsMatch(model.Email, FeedbackMessage.EmailPattern) || model.Email.Length > 120)
                model.Errors.Add(FeedbackMessage.EmailMessage);

            if (!FieldValidator.IsMatch(password, SiteUser.PasswordPattern))
                model.Errors.Add(SiteUser.PasswordMessage);

            if (password != (passwordConfirm ?? ""))
                model.Errors.Add("Пароли не совпадают.");

            if (model.Errors.Count == 0)
            {
                var taken = await Data.Users.FindAsync(u => string.Equals(u.Login, model.Login, StringComparison.OrdinalIgnoreCase));
                if (taken.Count > 0)
                {
                    model.Errors.Add("Этот логин уже занят.");
                }
            }

            if (model.Errors.Count > 0)
            {
                return await RenderAsync("Wiki/Register.html", model, "Регистрация", "register", status: 400);
            }

            var user = new SiteUser
            {
                Login = model.Login,
                DisplayName = model.DisplayName,
                Email = model.Email,
                Role = Roles.Reader,
                PasswordHash = PasswordHasher.Hash(password),
                CreatedAt = Now()
            };

            await Data.Users.AddAsync(user);

            // ORM не возвращает Id вставленной строки, поэтому достаём пользователя заново, чтобы сразу выполнить вход
            var created = (await Data.Users.FindAsync(u => string.Equals(u.Login, model.Login, StringComparison.OrdinalIgnoreCase))).FirstOrDefault();
            if (created != null)
            {
                SignIn(created);
            }

            return Redirect("/");
        }

        [Post("logout")]
        public IResponseResult Logout()
        {
            SignOut();
            return Redirect("/");
        }
    }
}
