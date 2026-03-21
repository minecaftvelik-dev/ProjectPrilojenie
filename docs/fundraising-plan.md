# VerifyShot Fundraising Preparation Plan

## Overview

Build five fundraising deliverables on top of the existing working product: a conversion-focused landing page with waitlist, a waitlist backend with email collection and stats, a pitch deck content document, a technical whitepaper, and a team section. All served from the same ASP.NET Core 8 app alongside the existing app at `/app`.

## Architecture Decisions

The existing app serves `index.html` from `api-dotnet/wwwroot/` via `app.UseStaticFiles()` and `app.MapFallbackToFile("index.html")`. The landing page will become the new root `/`, and the existing app will move to `/app`. This avoids a separate deployment while giving investors a polished first impression.

**Routing strategy:**
- `/` — Landing page (new `index.html`)
- `/app` — Existing product (renamed to `app.html`)
- `/api/waitlist` — New endpoint for email collection
- `/api/waitlist/stats` — Public stats endpoint (count only)
- `/whitepaper` — Whitepaper HTML page
- `/verify/*` — Serves `app.html` (deep links still work)

**Database:** Add a `WaitlistEntry` table to the existing PostgreSQL via EF Core.

## File Inventory

Existing files to modify:
- `api-dotnet/Program.cs` — Add waitlist endpoints, update routing/fallback
- `api-dotnet/wwwroot/index.html` — Rename to `app.html`

New files to create:
- `api-dotnet/wwwroot/index.html` — Landing page
- `api-dotnet/wwwroot/whitepaper.html` — Whitepaper page
- `docs/pitch-deck.md` — Structured pitch deck content
- `docs/whitepaper.md` — Full whitepaper source content
- `api-dotnet/wwwroot/favicon.svg` — SVG favicon
- `api-dotnet/wwwroot/robots.txt` — SEO
- `api-dotnet/wwwroot/sitemap.xml` — SEO

---

## Phase 1: Backend — Waitlist System

### 1.1 Add WaitlistEntry Entity (File: `api-dotnet/Program.cs`)

Add `WaitlistEntry` class after the `Evidence` class. Fields:
- `Id` (int, auto-increment)
- `Email` (string, required)
- `Source` (string — "landing", "whitepaper", etc.)
- `CreatedAtUtc` (DateTime)
- `IpAddress` (string, nullable)
- `UserAgent` (string, nullable)

Add `DbSet<WaitlistEntry>` to `AppDb`.

EF Core `EnsureCreated()` already runs at startup. If it doesn't create the table (because DB already exists), add manual `CREATE TABLE IF NOT EXISTS` SQL in the startup block.

### 1.2 Add Waitlist API Endpoints (File: `api-dotnet/Program.cs`)

**POST /api/waitlist:**
- Accepts JSON `{ "email": "...", "source": "..." }`
- Validates email format with regex
- Checks for duplicate email (return 200 with `{ already_registered: true }`)
- Inserts new record
- Returns `{ success: true, position: <total_count> }`

**GET /api/waitlist/stats:**
- Returns `{ count: <total_waitlist_count> }`
- Public, no auth

**Rate limiting:**
- Track by IP, max 5 signups per minute per IP
- Use in-memory `ConcurrentDictionary<string, (int count, DateTime window)>`

### 1.3 Update Routing (File: `api-dotnet/Program.cs`)

- Change `app.MapFallbackToFile("index.html")` to custom fallback
- Serve `app.html` for paths starting with `/app` or `/verify/`
- Serve `index.html` for everything else (landing page)
- Add explicit `app.MapGet("/whitepaper", ...)` that serves `whitepaper.html`

---

## Phase 2: Landing Page

### 2.1 Rename Existing App

Rename `api-dotnet/wwwroot/index.html` to `api-dotnet/wwwroot/app.html`.

### 2.2 Create Landing Page (File: `api-dotnet/wwwroot/index.html`)

Single-file HTML/CSS/JS. Dark theme matching the app (CSS vars: `--bg:#06080e`, `--c1:#38bdf8`, etc. from the existing app.html). Use Chakra Petch + Share Tech Mono fonts (same as app).

**Sections:**

1. **Hero Section**
   - Headline: "Immutable Proof Your Photos Are Real"
   - Subheadline: "Cryptographic evidence that photos are human-captured, not AI-generated. Anchored to Avalanche blockchain."
   - CTA: Email input + "Join the Waitlist" button (calls `POST /api/waitlist`)
   - Secondary CTA: "Try the App" linking to `/app`
   - Live counter: "X people on the waitlist" (from `GET /api/waitlist/stats`)
   - Badge: "Live on Avalanche Mainnet" with Snowtrace link to contract

2. **Problem Section**
   - Title: "AI Can Generate Any Photo. How Do You Prove Yours Is Real?"
   - Three problem cards: Deepfakes in journalism, Fabricated insurance claims, Tampered legal evidence

3. **Solution / How It Works**
   - Three-step flow: Capture → Hash & Seal → Verify Anywhere
   - Visual flow using CSS (numbered circles connected by lines)

4. **Use Cases**
   - Grid of 6 cards: Journalism, Legal Evidence, Insurance Claims, Real Estate, Supply Chain, Personal Records

5. **Trust Signals**
   - "Built on Avalanche" with Avalanche logo (inline SVG)
   - Contract address as clickable Snowtrace link
   - Stats: "X Photos Sealed" (from `GET /api/evidence` count), "Sub-2s Finality", "$0.01 Per Seal"

6. **Team Section**
   - Array of team members in JS, rendered as cards
   - Each: Name, Role, 1-line bio, optional LinkedIn
   - Placeholder with `TODO` comments
   - 2-col mobile, 3-col desktop grid

7. **Roadmap**
   - Q1 2026: MVP Launch (DONE), Avalanche mainnet
   - Q2 2026: Mobile app, API for integrations
   - Q3 2026: Video support, SDK
   - Q4 2026: Enterprise, multi-chain

8. **Footer CTA**
   - Second waitlist form
   - Links: Whitepaper, Try App, GitHub (placeholder), Contact

**Technical:**
- Waitlist form calls `POST /api/waitlist` with `{ email, source: "landing" }`
- Success state: "You're #N on the waitlist!"
- Stats counter fetched on load, animated count-up
- Evidence count from `/api/evidence`
- Responsive, mobile-first (768px, 1024px breakpoints)
- No external JS dependencies

---

## Phase 3: Whitepaper

### 3.1 Write Whitepaper Content (File: `docs/whitepaper.md`)

Structure:
1. **Abstract** (200 words)
2. **Introduction** (500 words) — Rise of generative AI, erosion of trust
3. **Problem Statement** (400 words) — Deepfake stats, why existing solutions fail
4. **Technical Architecture** (800 words) — System diagram, capture → hash → blockchain flow, smart contract details, why Avalanche
5. **Security Model** (400 words) — Threat model, what it proves vs doesn't prove
6. **Use Cases Deep Dive** (500 words) — Journalism, legal, insurance, real estate
7. **Tokenomics** (300 words) — Exploratory, clearly marked "Under Consideration"
8. **Roadmap** (300 words) — 4 phases
9. **Team** (placeholder)
10. **References**

### 3.2 Create Whitepaper HTML Page (File: `api-dotnet/wwwroot/whitepaper.html`)

Clean readable page, same dark theme. TOC sidebar on desktop (collapsible on mobile). "Back to Home" link. Waitlist CTA at bottom.

---

## Phase 4: Pitch Deck Content

### 4.1 Write Pitch Deck (File: `docs/pitch-deck.md`)

10 slides with speaker notes:

1. **Title** — "VerifyShot — Immutable Proof Photos Are Real"
2. **Problem** — "AI generates 15B+ images daily. Trust in photos is collapsing."
3. **Solution** — Three-step: Capture → Hash → Blockchain
4. **Demo** — Screenshots of capture, certificate, verify, on-chain check
5. **Market** — TAM $4.5B, SAM $800M, SOM $50M
6. **Business Model** — Freemium (10 free/mo), Pro ($9.99/mo), Enterprise (custom)
7. **Traction** — Live on mainnet, contract deployed, waitlist count, photos sealed
8. **Technology** — Stack, smart contract, batch registration, why Avalanche
9. **Team** — Placeholder
10. **Ask** — Seed round, use of funds (40% eng, 30% GTM, 20% ops, 10% legal), Avalanche grants

---

## Phase 5: Polish

### 5.1 Update manifest.json
- `start_url` to `/app`
- Update description to English

### 5.2 OpenGraph / SEO Meta Tags (landing page `<head>`)
- `og:title`, `og:description`, `og:image`, `og:url`
- `twitter:card`, `twitter:title`, `twitter:description`
- `<meta name="description">`

### 5.3 Favicon (File: `api-dotnet/wwwroot/favicon.svg`)
- Inline SVG: blue circle with checkmark, matching app logo
- Reference in both `index.html` and `app.html`

### 5.4 robots.txt and sitemap
- `robots.txt` allowing all crawlers
- `sitemap.xml` with `/`, `/app`, `/whitepaper`

---

## Execution Order

1. Phase 1.1 + 1.2 (Backend waitlist entity + endpoints)
2. Phase 2.1 (Rename index.html → app.html)
3. Phase 1.3 (Update routing — now safe since both files will exist)
4. Phase 2.2 (Landing page — largest task)
5. Phase 3.2 (Whitepaper HTML page)
6. Phase 5.1-5.4 (Polish)
7. Phase 3.1 (Whitepaper content)
8. Phase 4.1 (Pitch deck content)

## Risks

- **Medium**: Renaming `index.html` breaks fallback → update routing in same step
- **Medium**: `EnsureCreated()` may not add new table → fallback to manual CREATE TABLE IF NOT EXISTS
- **Low**: In-memory rate limiting resets on restart → acceptable at current scale
- **Medium**: `/verify/{id}` deep links must still work → fallback serves `app.html` for `/verify/*`

## Success Criteria

- [ ] Landing page loads at `/` with hero, waitlist, use cases, team, roadmap
- [ ] Waitlist signup works: form → DB → success with position number
- [ ] `/api/waitlist/stats` returns count
- [ ] Existing app works at `/app` (capture, gallery, verify, blockchain)
- [ ] `/verify/{id}` deep links work
- [ ] Whitepaper at `/whitepaper`
- [ ] Pitch deck at `docs/pitch-deck.md`
- [ ] OG meta tags for social sharing
- [ ] No duplicate emails in waitlist
- [ ] Rate limiting on waitlist endpoint
