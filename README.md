# Oblivionis

A spaced-repetition study app for practice exams. Import your own multiple-choice questions from a CSV file, answer them, and the app schedules each card for review based on how well you knew it (SM-2 algorithm).

MSSA Cloud Application Development final project.

## Features

- Sign up / log in (cookie authentication, hashed passwords)
- Import decks from CSV, in the app or on the web
- Review due cards plus a daily limit of new cards
- Explanations for every option after you answer
- Grade each card Again / Hard / Good / Easy to set the next review date
- Delete decks
- Same account and progress on the desktop app and the web version

## Tech stack

| Part | Technology |
|---|---|
| Client | .NET MAUI (C#, XAML) |
| API | ASP.NET Core Minimal API |
| Database | SQLite with Entity Framework Core |
| Hosting | Azure App Service (Linux) |

## Project structure

```
Oblivionis.App/   MAUI client: Login, Decks, Study and Import pages, ApiService
Oblivionis.Api/   Web API, database models, SM-2 scheduling, web UI (wwwroot)
```

## Run locally

1. Start the API: run `Oblivionis.Api/run.bat` (serves on `http://localhost:5080`).
2. Open the solution in Visual Studio and run `Oblivionis.App` (Windows Machine).
3. On the login page, set Server to `http://localhost:5080`, then register an account.

## CSV format

The first row is the column names.

```
Question,OptionA,OptionB,OptionC,OptionD,Answer,Tag,ExplainA,ExplainB,ExplainC,ExplainD,KeyPoint
```

`Answer` is the letter of the correct option, e.g. `C`. `Tag`, the explanations and `KeyPoint` are optional.
