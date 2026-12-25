# Збирання: образ із SDK. Запускати з кореня репозиторію:
#   docker build -f src/GymBooking.Api/Dockerfile -t gymbooking-api .
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/GymBooking.Domain src/GymBooking.Domain
COPY src/GymBooking.Application src/GymBooking.Application
COPY src/GymBooking.Infrastructure src/GymBooking.Infrastructure
COPY src/GymBooking.Api src/GymBooking.Api
RUN dotnet publish src/GymBooking.Api -c Release -o /app

# Робота: лише середовище виконання, без SDK і вихідного коду.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown app /data
VOLUME /data
USER app
ENV ConnectionStrings__Studio="Data Source=/data/gymbooking.db3"
EXPOSE 8080
ENTRYPOINT ["dotnet", "GymBooking.Api.dll"]
