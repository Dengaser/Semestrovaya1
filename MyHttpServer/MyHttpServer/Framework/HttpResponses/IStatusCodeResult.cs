namespace MyHttpServer.Framework.HttpResponses
{
    /// <summary>
    /// Необязательное дополнение к <see cref="IHttpResponseTypeResult"/>:
    /// результат сам задаёт HTTP-статус ответа (по умолчанию ControllerHandler отдаёт 200).
    /// </summary>
    public interface IStatusCodeResult
    {
        int StatusCode { get; }
    }
}
