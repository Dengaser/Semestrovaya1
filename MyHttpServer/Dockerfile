# ---------- 1. Сборка ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала только .csproj — слой с восстановлением пакетов кэшируется,
# и при правке кода NuGet заново не скачивается
COPY MyHttpServer/MyHttpServer.csproj MyHttpServer/
COPY MiniTemplateEngine/MiniTemplateEngine.csproj MiniTemplateEngine/
COPY MyHttpServer.ORM/MyHttpServer.ORM.csproj MyHttpServer.ORM/
RUN dotnet restore MyHttpServer/MyHttpServer.csproj

# Потом весь исходный код (bin/obj и прочий мусор отсекает .dockerignore)
COPY . .
RUN dotnet publish MyHttpServer/MyHttpServer.csproj -c Release -o /app/publish

# ---------- 2. Запуск ----------
# Проект — консольное приложение на HttpListener, ASP.NET не нужен: хватает runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 9999
ENTRYPOINT ["dotnet", "MyHttpServer.dll"]
