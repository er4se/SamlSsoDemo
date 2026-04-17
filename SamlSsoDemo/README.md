# SamlSsoDemo

Минимальный reference-проект на ASP.NET Core MVC для входа через SAML SSO в Microsoft Entra ID.

## Что делает проект

- отправляет пользователя в Microsoft Entra ID
- принимает SAML Response на ACS endpoint
- создает локальную cookie-сессию
- показывает claims аутентифицированного пользователя

## Быстрый старт

1. Откройте `appsettings.json`.
2. Подставьте свой tenant ID в `Saml2:IdPMetadata`.
3. В Microsoft Entra ID настройте SAML-приложение с параметрами:
   - Entity ID: `https://localhost:5001/SamlSsoDemo`
   - Reply URL: `https://localhost:5001/Auth/AssertionConsumerService`
4. Назначьте тестового пользователя на приложение.
5. При необходимости доверьте dev-certificate:

```bash
dotnet dev-certs https --trust
```

6. Запустите приложение:

```bash
dotnet run --launch-profile https
```

7. Откройте `https://localhost:5001`.
