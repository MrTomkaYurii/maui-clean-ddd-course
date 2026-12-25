# Збирання: важкий образ із SDK, у готовий сервер він не потрапить.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props .
COPY Todo.Server Todo.Server
RUN dotnet publish Todo.Server -c Release -o /app

# Робота: лише середовище виконання й наш код.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown app /data
VOLUME /data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Todo.Server.dll"]
