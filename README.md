# LetterboxdClone (.NET / ASP.NET Core)

**LetterboxdClone** is a **Letterboxd-inspired movie diary** built with **ASP.NET Core MVC (.NET 8)**, **PostgreSQL**, and **TMDB** (The Movie Database) for movie discovery + metadata.

> If you want to see it running: start the app, go to `/signup`, log at least **5** watched movies, then visit `/recommendations`.

---

## At a glance

| Category | What you get |
|---|---|
| **Auth** | Signup/Login/Logout, BCrypt password hashing, server-side sessions |
| **Diary** | Log watched movies (1–10 rating), log multiple watches |
| **Watchlist** | Add/remove watchlist items |
| **Ratings** | Store user ratings separately (and auto-log as watched) |
| **Lists** | Create lists + add/remove movies |
| **Recs** | Genre-based recommendations (needs ≥ **5** watched movies) |

---

## Screenshots (add yours)

Add screenshots under `docs/screenshots/` (not tracked here yet) and update the links below:

| Page | Screenshot |
|---|---|
| Login | `docs/screenshots/login.png` |
| Home | `docs/screenshots/home.png` |
| Your Movies | `docs/screenshots/your-movies.png` |
| Watchlist | `docs/screenshots/watchlist.png` |
| Recommendations | `docs/screenshots/recommendations.png` |
| Account | `docs/screenshots/account.png` |

---

## Tech stack

- **Backend**: ASP.NET Core MVC (`net8.0`)
- **Database**: PostgreSQL (EF Core + Npgsql)
- **ORM**: Entity Framework Core
- **External API**: TMDB v3 API
- **Auth/session**: Cookie-backed ASP.NET Core **Session** (in-memory session store)
- **Password hashing**: `BCrypt.Net-Next`

---

## Project layout

The solution is a single project:

- `LetterboxdClone.sln`: solution
- `LetterboxdClone/LetterboxdClone.csproj`: ASP.NET Core web project

Key folders inside `LetterboxdClone/`:

- `Controllers/`: MVC controllers + JSON endpoints
- `Data/`: `ApplicationDbContext` (EF Core DbContext)
- `Models/`: EF Core models (users, watched movies, watchlist, lists, ratings)
- `Services/`: `TmdbService` (TMDB API integration)
- `Middleware/`: `CustomLoginRequiredAttribute` + session helpers
- `Views/`: Razor pages
- `wwwroot/`: static assets (CSS/JS/images)

---

## Prerequisites

- **.NET SDK 8.x**
- **PostgreSQL** running locally (or reachable from your machine)
- A **TMDB API key**
  - Create one at TMDB and generate an API key from your account settings.

---

## Configuration

### Configuration sources (priority order)

The app pulls configuration from:

1. **Environment variables** (including values loaded from `.env`)
2. `appsettings.json`
3. `appsettings.Development.json` (in Development)

### 1) Database connection string

The connection string is configured in:

- `LetterboxdClone/appsettings.json`

Example (current default):

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=letterboxd_clone;Username=postgres;Password=1234"
}
```

The app uses **Npgsql** (PostgreSQL driver) and will connect on startup.

> Note: In `Program.cs`, the connection string is also passed through a replacement step for `your_password_here` using `DB_PASSWORD`. If you want to use that pattern, set your connection string password to `your_password_here` and then provide `DB_PASSWORD` in env.

### 2) TMDB API key

`TmdbService` needs a key. You can provide it in either place (env wins):

- Environment variable: **`TMDB_API_KEY`** (recommended)
- Or config: `LetterboxdClone/appsettings.json` → `TMDB:ApiKey`

### 3) Optional `.env` file (recommended for local dev)

The app loads a `.env` file at startup using `DotNetEnv` (see `Program.cs`).

Create a `.env` file in the **project root** (same folder you run `dotnet` from; typically `LetterboxdClone/`):

```bash
TMDB_API_KEY=your_real_tmdb_key
# Optional if you use "your_password_here" in the connection string:
DB_PASSWORD=your_db_password
```

You can also copy from `LetterboxdClone/env.example` and rename it to `.env`.

---

## Running the app (local)

### Quickstart (recommended)

From the repo root:

```bash
dotnet restore .\LetterboxdClone.sln
dotnet run --project .\LetterboxdClone\LetterboxdClone.csproj
```

By default, the development profile uses:

- `http://localhost:5187`
- `https://localhost:7239`

(See `LetterboxdClone/Properties/launchSettings.json`.)

### “Clean start” checklist

- **TMDB**: set `TMDB_API_KEY` (or `TMDB:ApiKey`)
- **Postgres**: ensure the DB exists (or create it) and credentials match your connection string
- **First run**: the app will create tables (see database section below)
- **Login**: create a user at `/signup`

---

## Database setup / migrations

This project includes EF Core migrations under `LetterboxdClone/Migrations/`.

### What happens on startup

On app startup, the code calls:

- `dbContext.Database.EnsureCreated();`

This will **create the database schema** if it doesn’t exist yet.

### Recommended workflow (EF migrations)

If you prefer migrations-driven schema changes (recommended for team/dev/prod parity), use EF Core CLI:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\LetterboxdClone\LetterboxdClone.csproj
```

To add a new migration:

```bash
dotnet ef migrations add YourMigrationName --project .\LetterboxdClone\LetterboxdClone.csproj
dotnet ef database update --project .\LetterboxdClone\LetterboxdClone.csproj
```

> Tip: `EnsureCreated()` and migrations are different approaches. If you plan to rely on migrations long-term, consider replacing `EnsureCreated()` with `Database.Migrate()` so startup applies migrations automatically.

---

## Authentication model

Authentication is **session-based**:

- On successful login, the app stores session keys like `UserId`, `UserEmail`, `Username`, `UserPfp`.
- `CustomLoginRequiredAttribute` enforces login on protected endpoints:
  - For **web pages**: redirects to `/login`
  - For **API routes** under `/api`: returns `401` JSON

Passwords are stored as **BCrypt hashes** (never plaintext).

---

## Architecture (visual)

### Request flow (high level)

```mermaid
flowchart LR
  B[Browser] -->|Razor pages| MVC[ASP.NET Core MVC]
  B -->|JSON fetch| API[/API Controllers/]
  MVC --> DB[(PostgreSQL)]
  API --> DB[(PostgreSQL)]
  API --> TMDB[(TMDB API)]
  MVC --> TMDB[(TMDB API)]
```

### Login-required behavior

```mermaid
flowchart TD
  R[Incoming request] --> S{Session has UserEmail?}
  S -- Yes --> OK[Continue to controller/action]
  S -- No --> P{Path starts with /api ?}
  P -- Yes --> J[Return 401 JSON]
  P -- No --> L[Redirect to /login]
```

## Core data model (tables)

High-level overview of the main EF Core entities:

- **`UsersData`**: users (username, email, password hash, profile picture path)
- **`UserMdata`**: watched movies
  - `MovieId` is the **TMDB movie id**
  - includes `Rating` (1–10) and `WatchedAt`
  - supports multiple watches of the same movie
- **`UserWdata`**: watchlist items (unique per `(UserId, MovieId)`)
- **`MovieRating`**: per-user rating for a TMDB movie (unique per `(UserId, TmdbId)`)
- **`MovieList`** / **`MovieListItem`**: custom lists and the TMDB movies inside them

Deletes cascade from `UsersData` to related entities.

---

## Routes & endpoints (high-signal)

### Pages (Razor)

- **`/login`**: login
- **`/signup`**: signup
- **`/home`**: homepage (requires login)
- **`/your-movies`**: your watched movies page (requires login)
- **`/watchlist`**: watchlist page (requires login)
- **`/recommendations`**: recommendations page (requires login; requires ≥ 5 watched movies)
- **`/account`**: account info page (requires login)

### JSON API

#### Movies / TMDB

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/movies` | Popular movies |
| GET | `/api/genres` | Genres |
| GET | `/api/movies/search?q=...` | Search |
| GET | `/api/genres/{genreId}/movies` | Movies by genre |
| GET | `/api/movie/{tmdbId}` | Movie details |

#### Watched movies / watchlist / ratings

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/your-movies/add` | Log watched movie (rating 1–10); supports `force` |
| GET | `/api/your-movies` | Get watched movie entries (enriched via TMDB) |
| POST | `/api/your-movies/remove` | Remove watched entry by `entry_id` |
| GET | `/api/your-movies/{tmdbId}/overall` | Average rating across all users (from watched entries) |
| GET | `/api/watchlist` | Get watchlist |
| POST | `/api/watchlist/add` | Add movie to watchlist |
| POST | `/api/watchlist/remove` | Remove movie from watchlist |
| GET | `/api/ratings` | Get your ratings |
| POST | `/api/ratings/rate` | Rate a movie; also logs it as watched |

#### Lists

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/lists` | Your lists |
| POST | `/api/lists/create` | Create a list |
| GET | `/api/lists/{listId}` | Items in a list (enriched via TMDB) |
| POST | `/api/lists/{listId}/add` | Add movie to list |
| POST | `/api/lists/{listId}/remove` | Remove movie from list |

#### Recommendations

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/recommendations/get` | Get recommendations payload (requires ≥ 5 watched movies) |
| GET | `/api/recommendations` | Alternate recommendations endpoint |

#### Account management

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/account-info` | Current user info |
| POST | `/api/account-info` | Update username/email/password |
| POST | `/api/account-info/pfp` | Upload profile picture |
| POST | `/api/account/delete` | Delete account (requires password) |

---

## Feature tour (what to try)

1. **Create an account** at `/signup`
2. **Browse popular movies** (homepage pulls from TMDB)
3. **Search** a movie and:
   - Add it to your **watchlist**
   - Log it as **watched** with a rating (1–10)
4. **Log at least 5 watched movies**, then open `/recommendations`
5. Create a **custom list** and add a few movies
6. Open `/account` and update your profile / profile picture

---

## Notes for developers

### Environment variables (reference)

| Name | Required | Used for |
|---|---:|---|
| `TMDB_API_KEY` | Yes (for TMDB features) | Calls to TMDB API |
| `DB_PASSWORD` | Optional | Replaces `your_password_here` in the configured connection string |

### Session behavior

This app uses **in-memory** session storage (`AddDistributedMemoryCache`):

- Restarting the app clears sessions
- For production, use a distributed session store (e.g., Redis)

---

## Common issues / troubleshooting

### TMDB calls return empty results

- Make sure **`TMDB_API_KEY`** is set (or `TMDB:ApiKey` is configured).
- Confirm your key is valid and not restricted.

### Database connection failures

- Confirm PostgreSQL is running and accessible.
- Verify the host/port/db/user/password in `ConnectionStrings:DefaultConnection`.
- If you are using the `DB_PASSWORD` replacement approach, ensure the connection string contains `your_password_here` and that `DB_PASSWORD` is set.

### Login doesn’t “stick”

This app uses server-side sessions (`AddSession`) with an **in-memory** cache store:

- Restarting the app will reset session state.
- For multi-instance hosting, replace the session store with Redis/SQL-backed distributed cache.

---

## Security notes (dev-focused)

- Do **not** commit real secrets (TMDB keys, DB passwords). Use environment variables or a local `.env`.
- Passwords are hashed with BCrypt; still, use HTTPS in real deployments.

---

## License / attribution

- Movie data is provided by **TMDB**. You are responsible for following TMDB’s terms and attribution requirements.


