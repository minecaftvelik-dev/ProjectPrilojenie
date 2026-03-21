# VerifyShot Pitch Deck

---

## Slide 1: Title

### Content

**VerifyShot**
*Immutable Proof Photos Are Real*

- Blockchain-anchored photo verification for a post-truth world
- Tagline: "Don't trust. Verify."

**verifyshot.com** | Avalanche Mainnet | Live Now

### Speaker Notes

Welcome. Every day, the line between real and fake gets harder to see. VerifyShot exists to draw that line back — permanently. We are building the trust layer for digital photography by anchoring cryptographic proof of photo authenticity directly to the blockchain. No special hardware, no complex workflows. Just open your browser, seal your photo, and create an immutable, independently verifiable record that the image is authentic. Today I want to show you why this matters, how it works, and where we are headed.

---

## Slide 2: Problem

### Content

**AI generates 15B+ images daily. Trust in photos is collapsing.**

- Deepfake images increased **900%** between 2020 and 2025
- 73% of consumers say they can no longer distinguish AI-generated photos from real ones
- Reuters Institute: **59% of people** distrust images shared on social media
- Legal proceedings increasingly challenge photographic evidence admissibility
- Insurance fraud losses exceed **$80B annually** in the US alone — photo manipulation is a growing vector
- Journalists risk publishing manipulated images, eroding institutional credibility

**Who suffers most:**
- Journalism — editorial credibility under siege
- Legal — photographic evidence faces mounting challenges in court
- Insurance — fraudulent claims backed by manipulated imagery
- Enterprise — brand and compliance risk from unverified visual content

### Speaker Notes

We are living through a crisis of visual trust. Generative AI now produces over fifteen billion images every single day. Deepfake imagery has grown nine hundred percent in the last five years. Nearly three quarters of consumers say they cannot tell real photos from AI-generated ones. This is not a theoretical problem — it is already hitting real industries. Journalists are second-guessing their own sources. Courts are questioning whether photographic evidence can be trusted. Insurance companies are seeing a surge in claims backed by manipulated photos. The cost of this trust deficit is enormous and growing. The world needs a simple, reliable way to prove a photo is real — and that proof needs to be permanent, tamper-proof, and independently verifiable.

---

## Slide 3: Solution

### Content

**Three steps. No hardware. Any browser.**

1. **Capture** — Take or upload a photo from any device with a browser
2. **Hash** — SHA-256 cryptographic fingerprint is generated client-side
3. **Seal** — Hash is permanently anchored to the Avalanche blockchain

**What you get:**
- A tamper-proof certificate of authenticity
- On-chain verification anyone can check — no account needed
- Immutable record on Avalanche C-Chain (contract `0x830df4C5941494a2862B1940Bf69245E967483F3`)
- Works on mobile, tablet, desktop — zero installs

**What makes it different:**
- No proprietary camera hardware required
- No app install — pure web
- Verification is public and permissionless
- Sub-2-second finality on Avalanche

### Speaker Notes

Our solution is radically simple. Step one: capture or upload a photo from any device with a web browser. Step two: we generate a SHA-256 cryptographic hash of the image entirely client-side — the photo never leaves the user's device unless they choose to store it. Step three: that hash is permanently written to the Avalanche blockchain, creating an immutable seal. Anyone can later verify the photo by re-hashing it and checking the result against the on-chain record. No account needed, no special software. The entire flow takes seconds. We deliberately chose to avoid requiring proprietary hardware or native app installs because the biggest barrier to adoption in this space is friction. VerifyShot works from any modern browser on any device, which means it meets users exactly where they already are.

---

## Slide 4: Demo

### Content

**Product Walkthrough**

- **Screen 1: Capture** — Clean, mobile-first interface. User taps "Seal a Photo," selects or captures an image. Upload progress shown in real time.
- **Screen 2: Certificate** — After sealing, user sees a verification certificate displaying the SHA-256 hash, timestamp, transaction hash, and block number. Certificate is downloadable as a shareable image.
- **Screen 3: Verify** — Anyone can visit the verify page, drag-and-drop a photo, and instantly check if it has been sealed. Green checkmark for verified, clear "not found" for unregistered images.
- **Screen 4: On-Chain Proof** — Direct link to Snowtrace (snowtrace.io) showing the transaction on Avalanche mainnet. Full transparency: contract address, method call, input data, block confirmation.

**Live product:** verifyshot.com/app

### Speaker Notes

Let me walk you through the product. On the capture screen, the user taps a single button to seal a photo. The interface is mobile-first and intentionally minimal — no learning curve. Once the photo is sealed, they see a certificate showing the cryptographic hash, the exact timestamp, and the Avalanche transaction hash. This certificate is downloadable and shareable. On the verification side, anyone — a journalist, an attorney, an insurance adjuster — can visit our verify page, drop in a photo, and get an instant answer: is this image sealed on-chain? Finally, for full transparency, every seal links directly to Snowtrace, Avalanche's block explorer, where the on-chain record is publicly visible. This is not trust-us verification. This is trust-math verification. The product is live today at verifyshot.com/app.

---

## Slide 5: Market

### Content

**Market Sizing**

- **TAM: $4.5B** — Global digital content authentication market. Encompasses all industries requiring verified digital media: news, legal, government, healthcare, insurance, social platforms.
- **SAM: $800M** — Photo verification specifically for journalism, legal proceedings, and insurance claims processing. These sectors have the strongest immediate regulatory and operational demand.
- **SOM: $50M** — Early adopters in journalism and legal. Independent journalists, photojournalists, small-to-mid law firms, and regional insurance carriers actively seeking solutions now.

**Market drivers:**
- Regulatory pressure (EU AI Act mandates provenance tracking for AI-generated content)
- Rising litigation around digital evidence admissibility
- Insurance industry modernization and fraud detection investment
- Platform liability concerns driving demand for content authenticity

### Speaker Notes

The total addressable market for digital content authentication is four and a half billion dollars and growing rapidly, driven by regulatory mandates like the EU AI Act and increasing litigation around digital evidence. Our serviceable addressable market — photo verification for journalism, legal, and insurance — is approximately eight hundred million dollars. These are sectors where the pain is acute and the willingness to pay is high. Our near-term serviceable obtainable market is fifty million dollars, focused on early adopters: independent journalists and photojournalists who need to prove their work is authentic, law firms handling cases where photographic evidence is central, and insurance carriers investing in fraud prevention technology. These are buyers who are actively looking for a solution today, and we are positioned to reach them with a product that is already live.

---

## Slide 6: Business Model

### Content

**Freemium SaaS + Usage-Based Pricing**

| Tier | Price | Seals/Month | Features |
|------|-------|-------------|----------|
| **Free** | $0 | 10 | Web seal and verify, basic certificate, community support |
| **Pro** | $9.99/mo | 500 | API access, bulk upload, priority support, custom certificates, analytics dashboard |
| **Enterprise** | Custom | Unlimited | White-label integration, SLA guarantee, dedicated account manager, SSO, audit logs, on-premise option |

**Unit economics:**
- Cost per seal: ~$0.01 (Avalanche gas)
- Gross margin at Pro tier: **>95%**
- Enterprise contracts: $25K-$100K+ ARR per customer

**Revenue expansion:**
- API consumption overages
- White-label licensing fees
- Archival storage add-on
- Compliance reporting packages

### Speaker Notes

Our business model is freemium SaaS with strong unit economics. The free tier gives users ten seals per month — enough to experience the product and build trust. Pro users pay nine ninety-nine per month for five hundred seals, API access, and priority support. At our current cost of approximately one cent per seal on Avalanche, the Pro tier delivers over ninety-five percent gross margin. Enterprise customers get white-label integration, SLA guarantees, and dedicated support at custom pricing — we expect enterprise contracts in the twenty-five to one hundred thousand dollar annual range. The beauty of this model is that the marginal cost of each seal is near zero, so every incremental customer drops almost entirely to the bottom line. We also see significant expansion revenue opportunities through API overages, archival storage, and compliance reporting add-ons as customers scale.

---

## Slide 7: Traction

### Content

**Live on Avalanche Mainnet — Not a Prototype**

- Smart contract deployed and operational: `0x830df4C5941494a2862B1940Bf69245E967483F3`
- Working product at **verifyshot.com/app**
- End-to-end flow complete: capture, hash, seal, verify
- Waitlist growing organically through word-of-mouth
- Sub-2-second transaction finality in production

**Milestones achieved:**
- Full-stack product shipped (frontend + API + smart contract)
- On-chain verification publicly accessible via Snowtrace
- Client-side hashing — photos never leave the user's device
- Mobile-responsive web app — no install friction

**Next milestones:**
- Launch Pro tier and billing integration (Q2 2026)
- API release for third-party integrations (Q2 2026)
- First enterprise pilot partnerships (Q3 2026)
- 10,000 seals on-chain (Q3 2026)

### Speaker Notes

This is not a slide deck with a promise. VerifyShot is live on Avalanche mainnet today. The smart contract is deployed and processing real transactions. The full product — capture, hash, seal, verify — works end to end at verifyshot.com/app. Our waitlist is growing organically, and we are seeing strong interest from journalists and legal professionals who have been searching for exactly this kind of tool. We have shipped a complete stack: a responsive frontend, a robust API layer, and an on-chain contract that anyone can independently audit. Our immediate roadmap focuses on launching the Pro billing tier in Q2, releasing our API for third-party integrations in the same quarter, and securing our first enterprise pilot partnerships by Q3. We are targeting ten thousand seals on-chain by the end of Q3 as our key traction metric.

---

## Slide 8: Technology

### Content

**Built for Speed, Security, and Scale**

**Stack:**
- **Frontend:** Vanilla JS, mobile-first responsive design
- **Backend:** ASP.NET Core 8, PostgreSQL
- **Blockchain:** Avalanche C-Chain (EVM-compatible)
- **Hashing:** SHA-256, computed client-side

**Smart Contract Architecture:**
- `registerHash(bytes32 hash)` — Seals a photo hash on-chain with timestamp and sender
- `verifyHash(bytes32 hash)` — Public, gas-free verification (view function)
- Batch registration support for gas efficiency at scale
- Immutable, non-upgradeable contract — trust by design

**Performance:**
- Sub-2-second finality on Avalanche
- ~$0.01 per seal (Avalanche gas cost)
- Client-side hashing — photos never transit to our servers for hashing
- Stateless verification — no account required to verify

**Why Avalanche:**
- EVM compatibility for developer ecosystem
- Low gas costs enable high-volume, low-friction sealing
- Sub-2-second finality — fastest time-to-proof in production L1s
- Established ecosystem with institutional credibility

### Speaker Notes

Our technology stack is deliberately lean and production-hardened. The backend runs on ASP.NET Core 8 with PostgreSQL for metadata storage. The blockchain layer uses Avalanche C-Chain, which gives us EVM compatibility, sub-two-second finality, and gas costs around one cent per transaction. The smart contract exposes two core functions: registerHash to seal a photo and verifyHash to check it. VerifyHash is a view function, meaning anyone can verify a photo for free without even having a wallet. We also support batch hash registration to optimize gas costs at scale. A critical design decision: hashing happens client-side. The photo itself never needs to leave the user's device. This is important for privacy-sensitive use cases in legal and journalism. The contract is intentionally non-upgradeable — once a hash is sealed, no one, including us, can alter or remove it. That is the point. We chose Avalanche specifically for its combination of low cost, fast finality, and institutional credibility. It is the right chain for a product that needs to be trusted by enterprises and courts.

---

## Slide 9: Team

### Content

**The Team Behind VerifyShot**

<!-- TODO: Add team member details -->

- **[Founder/CEO Name]** — [Background: relevant experience in blockchain, security, or media technology. Previous roles and achievements.]

<!-- TODO: Add CTO/technical co-founder -->
- **[CTO Name]** — [Background: relevant engineering experience. Blockchain development, cryptography, or systems architecture expertise.]

<!-- TODO: Add additional team members -->
- **[Business/BD Lead]** — [Background: relevant go-to-market experience in SaaS, media, legal tech, or insurance tech.]

<!-- TODO: Add advisors -->
**Advisors:**
- [Advisor 1] — [Domain expertise in journalism, legal, or blockchain]
- [Advisor 2] — [Domain expertise in enterprise SaaS or insurance]

### Speaker Notes

<!-- TODO: Update speaker notes with actual team backgrounds and narrative -->
Our team combines deep expertise in blockchain development, cryptographic systems, and the specific industries we serve. We understand both the technical challenge of building a trustworthy verification layer and the go-to-market challenge of reaching journalists, attorneys, and insurance professionals who need this product. We are actively building out our advisory board with domain experts in digital evidence law, investigative journalism, and enterprise blockchain adoption.

---

## Slide 10: The Ask

### Content

**Seed Round: $1.5M**

**Use of Funds:**

| Category | Allocation | Focus Areas |
|----------|-----------|-------------|
| **Engineering** | 40% ($600K) | Mobile apps, API platform, batch processing, SDK development, security audits |
| **Go-to-Market** | 30% ($450K) | Sales team, journalist/legal partnerships, conference presence, content marketing |
| **Operations** | 20% ($300K) | Infrastructure, cloud services, team expansion, customer success |
| **Legal & Compliance** | 10% ($150K) | IP protection, regulatory compliance, digital evidence standards participation |

**18-month runway** to reach key milestones:
- 50,000+ seals on-chain
- 500+ Pro subscribers
- 3-5 enterprise contracts signed
- API ecosystem with third-party integrations

**Avalanche Ecosystem Grants:**
- Actively pursuing Avalanche Foundation grant programs
- Aligned with Avalanche's push for real-world utility applications
- Grant funding would extend runway and accelerate ecosystem integrations

### Speaker Notes

We are raising a one and a half million dollar seed round. Forty percent goes to engineering — building out mobile apps, hardening the API platform, developing SDKs for third-party integration, and completing a formal security audit. Thirty percent goes to go-to-market — hiring our first sales hires focused on journalism and legal verticals, building partnerships, and establishing presence at key industry conferences. Twenty percent covers operations including infrastructure, cloud services, and team growth. The remaining ten percent funds legal and compliance work, including intellectual property protection and active participation in emerging digital evidence standards. This gives us an eighteen-month runway to hit our key milestones: fifty thousand seals on-chain, five hundred Pro subscribers, and three to five signed enterprise contracts. We are also actively pursuing grant funding from the Avalanche Foundation, which has programs specifically designed for projects building real-world utility on the Avalanche network. Grant funding would supplement this raise, extend our runway, and deepen our integration with the Avalanche ecosystem. We believe VerifyShot is positioned at the intersection of a massive market need and a maturing technology stack — and the timing is right to build the trust layer for digital photography.

---

*VerifyShot — Don't trust. Verify.*
*verifyshot.com | Avalanche Mainnet | Contract: 0x830df4C5941494a2862B1940Bf69245E967483F3*
