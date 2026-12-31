# Fitness API — ASP.NET Core REST API for Weight & Fitness Tracking

A REST API built with C# and ASP.NET Core for tracking body weight and fitness-related progress.

The API uses ASP.NET Core Controllers, Entity Framework Core, and SQLite to provide a persistent backend for weight tracking applications. It supports creating, retrieving, sorting, and deleting weight entries through a RESTful HTTP API.

This project is currently being developed as part of a developer course assignment and is intended to serve as the backend foundation for a future personal fitness tracking application.

## Current Status

The API currently supports creating, retrieving, sorting, and deleting weight entries.

The project uses ASP.NET Core Controllers, Entity Framework Core, and SQLite for persistent data storage.

## Features

* Create weight entries
* Retrieve all weight entries
* Retrieve a specific weight entry by ID
* Sort weight entries by recording date
* Delete weight entries
* Input validation
* Centralized error handling
* Persistent SQLite database
* Asynchronous database operations
* Swagger/OpenAPI documentation

## Tech Stack

* C#
* .NET 10
* ASP.NET Core Web API
* ASP.NET Core Controllers
* Entity Framework Core
* SQLite
* Swagger / OpenAPI

## Getting Started

### Prerequisites

* .NET 10 SDK
* .NET Entity Framework Core CLI tools (`dotnet-ef`)

If `dotnet ef --version` does not print a version, install the tools:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

If `dotnet ef` is still not found afterwards, open a new terminal. If that does not help, add the .NET tools directory to your `PATH`: `~/.dotnet/tools` on Linux and macOS, or `%USERPROFILE%\.dotnet\tools` on Windows.

### Run the project

Clone the repository and navigate to the project directory:

```bash
git clone https://github.com/ZEB1405/FitnessAPI
cd FitnessAPI
```

Restore the dependencies:

```bash
dotnet restore
```

Apply the database migrations:

```bash
dotnet ef database update
```

Start the application:

```bash
dotnet run
```

The API can then be tested using Swagger at:

```text
http://localhost:<port>/swagger
```

The port may differ depending on the local development environment.

Swagger is only available when `ASPNETCORE_ENVIRONMENT` is `Development`, which `dotnet run` sets by default.

## Database

The application uses SQLite with Entity Framework Core.

The database is created from EF Core migrations. To apply existing migrations:

```bash
dotnet ef database update
```

To create a new migration after changing the model:

```bash
dotnet ef migrations add <MigrationName>
```

Then apply it with:

```bash
dotnet ef database update
```

### Database location

By default the database is `weighttracker.db` in the directory the application is started from. To use another location, set the `WeightTracker` connection string, for example with an environment variable:

```bash
export ConnectionStrings__WeightTracker="Data Source=/var/lib/fitnessapi/weighttracker.db"
```

The directory must already exist. `dotnet ef database update` uses the same setting.

## API Endpoints

| Method | Endpoint                  | Description                      |
| ------ | ------------------------- | -------------------------------- |
| GET    | `/api/WeightEntries`      | Retrieve all weight entries      |
| GET    | `/api/WeightEntries/{id}` | Retrieve a specific weight entry |
| POST   | `/api/WeightEntries`      | Create a new weight entry        |
| DELETE | `/api/WeightEntries/{id}` | Delete a weight entry            |

### Sorting

Weight entries can be sorted by their recording date using the `sort` query parameter.

```text
GET /api/WeightEntries?sort=asc
```

Returns the oldest entries first.

```text
GET /api/WeightEntries?sort=desc
```

Returns the newest entries first.

The parameter is case-insensitive.

Unsupported values return `400 Bad Request`.

## Example POST Request

```json
{
  "weight": 93.4,
  "recordedAt": "2026-09-19T08:00:00+02:00",
  "notes": "Morning weigh-in"
}
```

A successful request returns:

```text
201 Created
```

The response contains the newly created weight entry, and the `Location` header links to it. The server assigns the `id`; any `id` in the request is ignored.

Times are stored and returned in UTC, so the example above returns `"recordedAt": "2026-09-19T06:00:00Z"`.

## Validation

* `weight` must be between `1` and `600`.
* `recordedAt` is required, must include a UTC offset (such as `Z` or `+02:00`), and cannot be in the future.

Invalid input returns:

```text
400 Bad Request
```

## Error Handling

The API uses centralized exception handling for unexpected server errors.

Known client errors, such as invalid input or requesting a weight entry that does not exist, return appropriate HTTP status codes.

| Status Code | Meaning                          |
| ----------- | -------------------------------- |
| 200         | Request completed successfully   |
| 201         | Resource created successfully    |
| 204         | Resource deleted successfully    |
| 400         | Invalid request or input         |
| 404         | Requested resource was not found |
| 500         | Unexpected server error          |

## Testing

Run the automated tests from the project directory:

```bash
dotnet test FitnessApi.Tests
```

The tests use an in-memory SQLite database and do not touch `weighttracker.db`.

The API can also be manually tested through Swagger/OpenAPI, or by sending the sample requests in `FitnessApi.http` from an editor that supports `.http` files. The main scenarios are:

* Retrieve an empty collection
* Create a valid weight entry
* Retrieve the created entry
* Retrieve a nonexistent entry
* Create an entry with invalid weight
* Sort entries ascending and descending
* Provide an invalid sort value
* Delete an existing entry
* Attempt to delete a nonexistent entry

## Future Plans

The API is intended to become the backend for a larger fitness tracking application.

Potential future functionality includes:

* User accounts and authentication
* Weight history and progress tracking
* Nutrition tracking
* Training and workout tracking
* Progress statistics
* Additional filtering and pagination
* A dedicated frontend application
* PostgreSQL as a production database

The scope of these features may change as the project develops.
