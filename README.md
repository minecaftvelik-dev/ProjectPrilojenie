# VerifyShot — Cryptographic Evidence for Photos

VerifyShot is a mobile-first web application that creates tamper-proof cryptographic certificates for photos. Take a photo, get a SHA-256 hash + certificate, and anyone can verify if the photo is original or modified.

## Use Cases

- **Insurance** — Photograph vehicle damage on-site, prove photos weren't manipulated
- **Legal** — Document evidence with cryptographic proof of authenticity
- **Construction** — Record site conditions with verifiable timestamps and GPS
- **Journalism** — Prove photos are unedited originals

## How It Works

1. Open the app on your phone
2. Take a photo using the built-in camera
3. The server computes a SHA-256 hash and creates a certificate
4. Share the certificate code with anyone
5. They upload the photo + paste the code → app confirms ORIGINAL or MODIFIED

## Tech Stack

- **Frontend**: HTML/CSS/JS (PWA, mobile-first)
- **API**: ASP.NET Core 8 (Minimal API)
- **Crypto Service**: Python FastAPI
- **Database**: PostgreSQL

## Prerequisites

- [Python 3.8+](https://www.python.org/downloads/) (check "Add to PATH" during install)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL](https://www.postgresql.org/download/)
- [ngrok](https://ngrok.com/download) (free account, for phone testing)

## Quick Start (Windows)

### 1. Clone the repo

```bash
git clone https://github.com/YOUR_USERNAME/verifyshot.git
cd verifyshot
```

### 2. Run first-time setup

Double-click `SETUP.bat` or run:

```bash
SETUP.bat
```

This will:
- Check that Python, .NET, and PostgreSQL are installed
- Ask for your PostgreSQL password and create a `.env` file
- Create the `verifyshot` database
- Install Python packages
- Restore .NET packages

### 3. Start the app

Double-click `START.bat` or run:

```bash
START.bat
```

### 4. Test from your phone

Open a new terminal and run:

```bash
ngrok http 5000
```

Open the HTTPS link on your phone.

### 5. Stop everything

Double-click `STOP.bat`

## Manual Setup (Linux/Mac)

### 1. Create PostgreSQL database

```bash
psql -U postgres -c "CREATE DATABASE verifyshot;"
```

### 2. Create .env file

```bash
cp .env.example .env
# Edit .env with your PostgreSQL password
```

### 3. Start Python crypto service

```bash
cd crypto-python
pip install -r requirements.txt
python main.py
```

### 4. Start ASP.NET API

```bash
cd api-dotnet
dotnet restore
dotnet run
```

### 5. Open in browser

Go to `http://localhost:5000`

## Project Structure

```
verifyshot/
├── frontend/          # Mobile PWA (HTML/CSS/JS)
│   ├── index.html     # Main app with 3 tabs
│   └── manifest.json  # PWA manifest
├── api-dotnet/        # ASP.NET Core API
│   ├── Program.cs     # All API endpoints
│   ├── VerifyShot.Api.csproj
│   └── appsettings.json
├── crypto-python/     # Python crypto microservice
│   ├── main.py
│   └── requirements.txt
├── SETUP.bat          # First-time setup (Windows)
├── START.bat          # Start all services (Windows)
├── STOP.bat           # Stop all services (Windows)
├── .env.example       # Environment variables template
└── .gitignore
```

## API Endpoints

| Method | URL | Description |
|--------|-----|-------------|
| POST | `/api/evidence/photo` | Upload photo, get hash + certificate |
| GET | `/api/evidence/{id}` | Get evidence details |
| GET | `/api/evidence/{id}/photo` | Get the actual photo |
| POST | `/api/evidence/{id}/verify` | Upload file and compare hash |
| GET | `/api/evidence` | List all evidence |

## Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `DATABASE_URL` | see appsettings.json | PostgreSQL connection string |
| `PORT` | `5000` | API server port |

## License

MIT
