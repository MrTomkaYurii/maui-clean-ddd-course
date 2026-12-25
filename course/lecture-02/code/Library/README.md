# Бібліотека: приклади частини 1 лекції 2

```bash
dotnet run -- join        # один приклад
dotnet run -- all         # усі, крім PostgreSQL
```

Приклад `isolation` показує два одночасні сеанси на справжньому сервері. Йому потрібен Docker:

```bash
docker run -d --name library-pg -e POSTGRES_PASSWORD=library -p 55432:5432 postgres
dotnet run -- isolation
docker rm -f library-pg
```

Пароль тут навчальний і годиться лише для бази на власному комп'ютері.
