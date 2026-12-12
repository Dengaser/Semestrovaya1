using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace MyHttpServer.Framework.HttpResponses
{
    public interface IHttpResponseTypeResult
    {
        byte[] Execute(HttpListenerContext context);
    }
}
