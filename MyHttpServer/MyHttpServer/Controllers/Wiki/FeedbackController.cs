using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Results;
using MyHttpServer.Framework.Validation;
using MyHttpServer.Models.Views;
using MyHttpServer.Models.Wiki;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controllers.Wiki
{
    /// <summary>
    /// Форма «Предложить правку»:
    ///   GET  /feedback         — форма
    ///   POST /feedback/send    — отправка
    ///   GET  /feedback/thanks  — страница после успешной отправки
    /// </summary>
    [HttpController("feedback")]
    public class FeedbackController : SiteControllerBase
    {
        public FeedbackController() : this(WikiData.Create())
        {
        }

        public FeedbackController(WikiData data) : base(data)
        {
        }

        [Get("")]
        public Task<IResponseResult> Index()
        {
            return RenderFormAsync(new FeedbackModel(), 200);
        }

        [Post("send")]
        public async Task<IResponseResult> Send(string name, string email, string topic, string message)
        {
            var feedback = new FeedbackMessage
            {
                Name = (name ?? "").Trim(),
                Email = (email ?? "").Trim(),
                Topic = (topic ?? "").Trim(),
                Message = (message ?? "").Trim(),
                CreatedAt = Now()
            };

            Dictionary<string, string> errors = FieldValidator.Validate(FieldMeta.For(typeof(FeedbackMessage)), field => field switch
            {
                nameof(FeedbackMessage.Name) => feedback.Name,
                nameof(FeedbackMessage.Email) => feedback.Email,
                nameof(FeedbackMessage.Topic) => feedback.Topic,
                nameof(FeedbackMessage.Message) => feedback.Message,
                _ => null
            });

            if (errors.Count > 0)
            {
                // Форма показывается снова с введёнными значениями и списком ошибок
                var model = new FeedbackModel
                {
                    Name = feedback.Name,
                    Email = feedback.Email,
                    Message = feedback.Message,
                    Errors = errors.Values.ToList()
                };

                return await RenderFormAsync(model, 400, feedback.Topic);
            }

            await Data.Feedback.AddAsync(feedback);
            return Redirect("/feedback/thanks");
        }

        [Get("thanks")]
        public Task<IResponseResult> Thanks()
        {
            return MessageAsync("Спасибо!", "Ваше сообщение отправлено. Мы обязательно его прочитаем.");
        }

        private Task<IResponseResult> RenderFormAsync(FeedbackModel model, int status, string selectedTopic = "")
        {
            model.Topics = FieldMeta.For(typeof(FeedbackMessage))
                .First(f => f.Name == nameof(FeedbackMessage.Topic))
                .StaticOptions();

            foreach (OptionItem option in model.Topics)
            {
                option.Selected = option.Value == selectedTopic;
            }

            return RenderAsync("Wiki/Feedback.html", model, "Предложить правку", "feedback", status);
        }
    }
}
