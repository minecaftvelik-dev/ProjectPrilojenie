# VerifyShot: Cryptographic Photo Verification Anchored to Blockchain

**Version 1.0 -- March 2026**

---

## Table of Contents

1. [Abstract](#abstract)
2. [Introduction](#introduction)
3. [Problem Statement](#problem-statement)
4. [Technical Architecture](#technical-architecture)
5. [Security Model](#security-model)
6. [Use Cases Deep Dive](#use-cases-deep-dive)
7. [Tokenomics](#tokenomics)
8. [Roadmap](#roadmap)
9. [Team](#team)
10. [References](#references)

---

## 1. Abstract

VerifyShot is a photo verification system that produces tamper-evident cryptographic proof of a photograph's authenticity at the moment of capture. The system computes a SHA-256 hash of each image immediately after it is taken, then permanently anchors that hash to the Avalanche C-Chain blockchain via a purpose-built smart contract deployed at `0x830df4C5941494a2862B1940Bf69245E967483F3`.

The resulting on-chain record establishes two immutable facts: that a specific photograph existed at a precise point in time, and that it has not been altered since. Any subsequent modification to the image -- even a single pixel change -- produces a completely different hash, making tampering immediately detectable.

VerifyShot addresses the growing crisis of trust in visual media driven by advances in generative AI. Unlike metadata-based approaches or invisible watermarks, which can be stripped or forged, a blockchain-anchored hash provides verification that is independent of the image file itself and resistant to all known forms of post-capture manipulation. The system is designed for use by journalists, legal professionals, insurance adjusters, and any domain where photographic evidence must be provably authentic.

The platform is live in production, with sub-2-second finality on Avalanche and per-transaction costs averaging under $0.01 USD.

---

## 2. Introduction

The rapid advancement of generative artificial intelligence has fundamentally altered the relationship between photographs and truth. Tools such as Stable Diffusion, Midjourney, and DALL-E can produce photorealistic images of events that never occurred. More critically, inpainting and outpainting techniques allow targeted modification of genuine photographs -- removing objects, inserting people, or altering scenes -- in ways that are increasingly undetectable to both human observers and automated forensic tools.

This technological shift arrives at a moment when visual media carries extraordinary evidentiary weight. Photographs serve as primary evidence in courtrooms, insurance claims, journalistic investigations, and regulatory proceedings. The implicit assumption underlying all of these applications is that a photograph is a faithful representation of a physical scene at a specific moment. That assumption is no longer safe.

The consequences are already visible. Manipulated images have been used to fabricate evidence in legal disputes, to create fraudulent insurance claims, and to spread disinformation at scale. Perhaps more insidiously, the mere existence of these capabilities has produced a "liar's dividend" -- a dynamic in which genuine photographic evidence can be dismissed as potentially fabricated, undermining legitimate documentation even when no manipulation has occurred.

Existing countermeasures have proven insufficient. Camera manufacturers have experimented with signed metadata (e.g., the C2PA standard), but metadata can be stripped during routine operations like sharing via messaging apps, uploading to social media, or transferring between devices. Digital watermarking embeds signals within the image itself, but watermarks can be removed through re-encoding, screenshot capture, or adversarial attacks specifically designed to defeat them. Forensic analysis techniques such as Error Level Analysis (ELA) and noise pattern detection produce probabilistic results that degrade as generative models improve and are unsuitable for definitive evidentiary determinations.

VerifyShot takes a fundamentally different approach. Rather than attempting to embed proof within the image -- where it is vulnerable to removal or degradation -- the system externalizes the proof to an immutable public ledger. The SHA-256 hash of an original photograph is computed at the moment of capture and permanently recorded on the Avalanche blockchain. Verification requires only recomputing the hash of any candidate image and comparing it against the on-chain record. This comparison is deterministic, instantaneous, and conclusive: either the hashes match, confirming the image is unmodified, or they do not.

This paper describes the technical architecture of VerifyShot, its security model and limitations, target use cases, and the project roadmap.

---

## 3. Problem Statement

The scale of AI-generated visual content has grown exponentially. By early 2026, an estimated 90% of online content may be synthetically generated or modified according to projections by Europol and the World Economic Forum [1]. Deepfake detection tools, which once achieved accuracy rates above 95%, now struggle to maintain 70% accuracy against state-of-the-art generators [2]. The arms race between generation and detection is structurally asymmetric: generators only need to fool detectors once, while detectors must succeed every time.

The inadequacy of existing solutions can be summarized across three categories:

**Metadata-based approaches (EXIF, C2PA).** Camera-embedded metadata and content credentials are attached to the image file itself. They are routinely stripped by social media platforms, messaging applications, email clients, and image editing software. Even when preserved, metadata can be spoofed with freely available tools. The C2PA standard is a meaningful step forward, but its value depends on universal adoption across the entire image lifecycle -- a condition that does not hold in practice and will not hold for years, if ever.

**Digital watermarking.** Invisible watermarks embedded in the pixel data of an image can survive some transformations (e.g., JPEG recompression, cropping), but they are fundamentally limited by the requirement that they not visibly degrade the image. This constraint bounds the amount of information that can be embedded and the robustness of that embedding. Research has demonstrated successful watermark removal through diffusion-based purification, adversarial perturbation, and simple screenshot-and-recapture attacks [3].

**Forensic analysis.** Techniques such as ELA, PRNU (Photo Response Non-Uniformity) analysis, and GAN fingerprint detection are probabilistic. They produce confidence scores, not binary determinations. Courts and regulatory bodies increasingly require definitive evidence, not expert opinions about likelihood. Furthermore, as generative models become more sophisticated, the statistical artifacts these tools detect are systematically eliminated.

**What is needed is a verification mechanism that is deterministic, tamper-evident, independent of the image file, and publicly auditable.** A cryptographic hash anchored to an immutable blockchain satisfies all four requirements. The hash is deterministic -- the same image always produces the same hash. It is tamper-evident -- any modification changes the hash. It is independent -- the proof exists on-chain, not within the file. And it is publicly auditable -- anyone can verify a hash against the blockchain without trusting any centralized authority.

---

## 4. Technical Architecture

### 4.1 System Overview

```
+-------------------+     +-------------------+     +--------------------+
|                   |     |                   |     |                    |
|   Client Device   |---->|   VerifyShot API   |---->|   PostgreSQL DB    |
|   (Web/Mobile)    |     |   (.NET 8)        |     |   (Evidence Store) |
|                   |     |                   |     |                    |
+-------------------+     +--------+----------+     +--------------------+
                                   |
                                   | Async Queue
                                   v
                          +--------+----------+
                          |                   |
                          |  Background Worker |
                          |  (Blockchain Tx)  |
                          |                   |
                          +--------+----------+
                                   |
                                   | JSON-RPC
                                   v
                          +--------+----------+
                          |                   |
                          |  Avalanche C-Chain |
                          |  HashRegistry.sol |
                          |                   |
                          +-------------------+
```

### 4.2 Capture and Hashing Flow

The end-to-end process from photo capture to blockchain confirmation follows these steps:

1. **Capture.** The user takes a photograph through the VerifyShot web application. The camera feed is accessed via the browser's `getUserMedia` API with high-resolution constraints (1920x1080 ideal). Optional GPS coordinates are captured with user permission.

2. **Upload and Hash Computation.** The image is uploaded to the VerifyShot API as a multipart form submission. The server writes the image to persistent storage and computes its SHA-256 hash over the raw file bytes. SHA-256 is a NIST-standardized cryptographic hash function that produces a 256-bit (64 hex character) digest. It is computationally infeasible to find two distinct inputs that produce the same hash (collision resistance) or to reconstruct the input from the hash (preimage resistance).

3. **Evidence Record Creation.** The server creates an evidence record in PostgreSQL containing the hash, timestamp, capture method, optional geolocation, file size, and a unique evidence ID (UUID v4). The record's `blockchain_status` is set to `pending`.

4. **Blockchain Queue.** The evidence ID is written to an asynchronous in-memory channel. This decouples the user-facing API response (which returns immediately) from the blockchain transaction (which may take 1-2 seconds).

5. **Blockchain Registration.** A background worker reads from the queue and submits the SHA-256 hash to the `HashRegistry` smart contract on Avalanche C-Chain via JSON-RPC. Upon transaction confirmation, the evidence record is updated with the transaction hash, on-chain timestamp, and `confirmed` status.

6. **Verification.** Any party can verify a photograph by computing its SHA-256 hash and querying the smart contract's `verifyHash` function. The contract returns whether the hash exists, the registration timestamp, and the registrant address.

### 4.3 Smart Contract: HashRegistry

The `HashRegistry` contract is deployed at `0x830df4C5941494a2862B1940Bf69245E967483F3` on Avalanche C-Chain (chain ID 43114). It is written in Solidity 0.8.20 and provides three functions:

- **`registerHash(bytes32 hash)`** -- Records a hash with `block.timestamp` and `msg.sender`. Reverts if the hash is already registered, preventing overwrite attacks.
- **`registerBatch(bytes32[] calldata hashes)`** -- Registers up to 100 hashes in a single transaction. Silently skips hashes that are already registered. This function reduces gas costs by amortizing the base transaction fee across multiple registrations.
- **`verifyHash(bytes32 hash)`** -- A `view` function (no gas cost for callers) that returns `(bool exists, uint256 timestamp, address registrant)`.

Each registration emits a `HashRegistered` event indexed by hash and registrant, enabling efficient off-chain indexing and auditing through event log queries.

The contract is intentionally minimal. It contains no owner, no upgradability proxy, no pause mechanism, and no admin functions. Once deployed, its behavior is fixed and cannot be altered by any party, including the VerifyShot team. This design choice maximizes trust: the contract does exactly what its source code specifies, permanently.

### 4.4 Why Avalanche

The choice of Avalanche C-Chain as the anchor layer is driven by four factors:

- **Finality.** Avalanche achieves sub-2-second transaction finality through its Snowman consensus protocol. Unlike probabilistic finality chains (e.g., Ethereum's ~15-minute practical finality), Avalanche transactions are irreversible once confirmed. This is critical for evidentiary applications where the certainty of a timestamp matters.
- **Cost.** Transaction fees on Avalanche C-Chain average under $0.01 USD, making it economically viable to register individual photographs. For comparison, equivalent operations on Ethereum mainnet would cost $1-50 depending on network congestion.
- **EVM Compatibility.** Avalanche C-Chain is fully EVM-compatible, allowing the use of mature Solidity tooling (Foundry, Hardhat), standard ABIs, and existing Ethereum libraries (Nethereum in the .NET backend).
- **Ecosystem Maturity.** Avalanche has established block explorers (Snowtrace), reliable RPC infrastructure, and a proven track record of uptime since mainnet launch in 2020.

### 4.5 Batch Registration

For high-throughput scenarios (e.g., security camera feeds, event documentation), the `registerBatch` function accepts up to 100 hashes per transaction. This reduces the per-hash cost from approximately $0.008 (individual registration) to approximately $0.002 (batched), a 4x improvement. The background worker can be configured to accumulate hashes over a configurable window before submitting a batch.

---

## 5. Security Model

### 5.1 What VerifyShot Proves

The system provides cryptographic proof of two properties:

1. **Existence at time T.** A photograph with a specific SHA-256 hash was registered on the blockchain at a specific timestamp. The timestamp is set by the Avalanche network validators, not by the VerifyShot server, providing third-party attestation.

2. **Integrity since time T.** If a candidate image's SHA-256 hash matches the on-chain record, the image has not been modified in any way since registration. SHA-256's collision resistance (2^128 security level) makes it computationally infeasible to find a different image that produces the same hash.

### 5.2 What VerifyShot Does Not Prove

The system explicitly does not prove:

- **Content accuracy.** The photograph may depict a staged scene, a printed image of a different scene, or a screen displaying a generated image. VerifyShot proves the file is unaltered, not that its contents are a faithful representation of reality.
- **Identity of the photographer.** The system records the wallet address of the registrant, not the identity of the person who captured the image. Identity binding requires integration with external identity verification systems.
- **Exclusivity.** The same photograph can be captured by multiple devices simultaneously. VerifyShot proves that *this specific file* existed at time T, not that no other copy exists.
- **Pre-registration manipulation.** If an image is manipulated *before* being submitted to VerifyShot, the system will faithfully register the hash of the manipulated version. The capture method metadata (`live_web_capture`) provides a signal about provenance, but this is a trust assumption about the client, not a cryptographic guarantee.

### 5.3 Threat Model

| Threat | Mitigation |
|--------|------------|
| Post-registration image tampering | SHA-256 hash comparison detects any modification |
| Backdating (claiming earlier registration) | Timestamp is set by Avalanche validators, not the client |
| Hash overwrite attack | Smart contract reverts on duplicate registration |
| Server compromise | On-chain records are independent of server state |
| Blockchain reorg / rollback | Avalanche's deterministic finality prevents reorgs |
| Preimage attack (reconstructing image from hash) | SHA-256 preimage resistance (2^256 security) |
| Quantum computing threat | SHA-256 retains 2^128 security against Grover's algorithm; migration path to SHA-3 or post-quantum hashes is straightforward |

### 5.4 Client Trust Boundary

The capture method field distinguishes between `live_web_capture` (photo taken through the VerifyShot camera interface) and other submission methods. While `live_web_capture` provides higher assurance that the image was captured in real-time, a sophisticated attacker could modify the client-side code to submit pre-existing or manipulated images with a `live_web_capture` label. Future versions will address this through device attestation (WebAuthn), trusted execution environments, and server-side liveness verification.

---

## 6. Use Cases Deep Dive

### 6.1 Journalism and Investigative Reporting

News organizations face a dual crisis: their audiences increasingly distrust published photographs, and adversaries increasingly distribute fabricated ones. VerifyShot enables journalists to seal photographs at the moment of capture, creating a chain of custody that begins at the camera sensor. When a photograph is challenged as fake, the news organization can direct skeptics to the on-chain verification record -- a proof that is publicly auditable and does not require trusting the publisher.

For conflict zone reporting, where images are routinely contested, the immutable timestamp provides additional value: it proves the photograph existed before a particular event was publicly known, countering claims of after-the-fact fabrication.

### 6.2 Legal Evidence and Chain of Custody

Courts increasingly scrutinize digital photographs for authenticity. The Federal Rules of Evidence (Rule 901) require authentication of digital evidence, and opposing counsel routinely challenge photographs as manipulated. VerifyShot's blockchain record provides a form of authentication that is independent of the submitting party: the hash exists on a public blockchain, timestamped by a decentralized validator set, and verifiable by any party with an internet connection.

For law enforcement and legal professionals, the system supports the chain of custody requirement by recording the precise moment a photograph was sealed, the registration address, and the transaction hash linking to the public ledger. This creates an auditable trail from capture to courtroom.

### 6.3 Insurance Claims

Insurance fraud through manipulated photographic evidence costs the industry billions annually. Property damage claims, vehicle accident documentation, and medical injury photographs are all susceptible to manipulation. VerifyShot enables policyholders to seal damage photographs immediately after an incident, and enables adjusters to verify that submitted photographs have not been altered since the claimed time of capture.

The batch registration feature is particularly relevant for insurance applications, where adjusters may photograph dozens of items at a single site visit and need to seal all images efficiently.

### 6.4 Real Estate and Property Documentation

Property condition documentation is critical for rental agreements, construction progress tracking, and dispute resolution. Landlords and tenants can use VerifyShot to create tamper-proof records of a property's condition at move-in and move-out. Construction firms can document project milestones with verifiable timestamps.

The GPS metadata, when available, adds a spatial dimension to the temporal proof: not only did this photograph exist at time T, but the device that captured it reported being at location L.

---

## 7. Tokenomics

> **Status: Under Consideration**
>
> The following describes exploratory models for a potential utility token. No token has been issued or committed to. These concepts are subject to significant revision based on regulatory analysis, market conditions, and community feedback.

### 7.1 Utility Token Concept

A native utility token (working name: VSHOT) could serve as the payment mechanism for hash registration fees, replacing direct AVAX gas payments. This would decouple the user experience from AVAX price volatility and enable predictable per-seal pricing.

Potential utility functions:

- **Sealing fees.** Users spend VSHOT to register photo hashes. A portion of fees is burned to create deflationary pressure, while the remainder funds protocol development and infrastructure.
- **Verification credits.** Enterprises purchase VSHOT in bulk for high-volume verification operations, receiving volume discounts encoded in a tiered smart contract.

### 7.2 Staking and Validation

A staking mechanism could align incentives for infrastructure operators who run VerifyShot API nodes. Staked VSHOT would serve as a bond guaranteeing service availability and correct behavior. Slashing conditions would penalize nodes that submit incorrect hashes or experience excessive downtime.

### 7.3 Governance

Token holders could participate in protocol governance decisions, including fee adjustments, feature prioritization, chain expansion votes, and treasury allocation. A time-weighted voting model (longer staking duration equals greater voting power) would favor long-term aligned participants over short-term speculators.

---

## 8. Roadmap

### Q1 2026: MVP Launch -- DONE

- Core web application with live camera capture
- SHA-256 hashing and PostgreSQL evidence storage
- HashRegistry smart contract deployed to Avalanche C-Chain mainnet
- Asynchronous blockchain registration with background worker
- On-chain verification (both server-side lookup and direct contract query)
- Gallery with certificate display and Snowtrace transaction links
- GPS metadata capture (optional, with user permission)

### Q2 2026: Mobile App and Public API

- Native iOS and Android applications with hardware camera integration
- Device attestation for enhanced capture provenance
- Public REST API with API key authentication and rate limiting
- Developer documentation and SDK for JavaScript/TypeScript
- Webhook notifications for blockchain confirmation events

### Q3 2026: Video Support and SDK

- Video file hashing and registration (frame-by-frame hash tree)
- Multi-language SDK (Python, Go, Java, .NET)
- Bulk upload interface for enterprise customers
- Enhanced forensic metadata (device fingerprint, sensor data)
- Integration partnerships with news wire services

### Q4 2026: Enterprise and Multi-Chain

- Enterprise dashboard with team management and audit logs
- Multi-chain deployment (Ethereum L2s, Polygon, Base) for redundancy
- On-premise deployment option for regulated industries
- Court-admissible certificate generation (PDF with QR verification code)
- White-label solution for insurance and legal technology providers

---

## 9. Team

<!-- TODO: Add team members with the following structure -->
<!-- - Name, Role -->
<!-- - Background / relevant experience -->
<!-- - LinkedIn or other public profile -->
<!-- - Photo (optional) -->

<!-- TODO: Add advisors section -->
<!-- - Name, Advisory Role -->
<!-- - Relevant expertise -->
<!-- - Current position / affiliation -->

<!-- TODO: Consider including -->
<!-- - Number of full-time team members -->
<!-- - Key technical hires planned -->
<!-- - Geographic distribution -->

*Team section to be completed prior to publication.*

---

## 10. References

[1] Europol, "Facing Reality? Law Enforcement and the Challenge of Deepfakes," Europol Innovation Lab, 2022. Available: https://www.europol.europa.eu/publications-events/publications/facing-reality-law-enforcement-and-challenge-of-deepfakes

[2] M. Groh, Z. Epstein, C. Firestone, and R. Picard, "Deepfake Detection by Human Crowds, Machines, and Machine-Informed Crowds," *Proceedings of the National Academy of Sciences*, vol. 119, no. 1, 2022.

[3] Z. Zhao, J. Liu, H. Li, et al., "On the Robustness of Invisible Watermarks for AI-Generated Images," arXiv preprint arXiv:2310.18834, 2023.

[4] National Institute of Standards and Technology, "FIPS PUB 180-4: Secure Hash Standard (SHS)," NIST, 2015. Available: https://csrc.nist.gov/publications/detail/fips/180/4/final

[5] Avalanche Foundation, "Avalanche Platform Whitepaper," 2020. Available: https://www.avalabs.org/whitepapers

[6] Coalition for Content Provenance and Authenticity (C2PA), "C2PA Technical Specification v1.3," 2023. Available: https://c2pa.org/specifications/specifications/1.3/index.html

[7] Federal Rules of Evidence, Rule 901 -- Authenticating or Identifying Evidence, United States Courts. Available: https://www.law.cornell.edu/rules/fre/rule_901

[8] S. Nakamoto, "Bitcoin: A Peer-to-Peer Electronic Cash System," 2008. (Foundational reference for blockchain-based timestamping.)

[9] B. Gipp, N. Meuschke, and A. Gernandt, "Decentralized Trusted Timestamping using the Crypto Currency Bitcoin," *Proceedings of the iConference*, 2015.

[10] OpenAI, "DALL-E 3 System Card," 2023. Available: https://cdn.openai.com/papers/DALL_E_3_System_Card.pdf

---

*This document is provided for informational purposes. Technical specifications are subject to change as the platform evolves. Smart contract source code is publicly verifiable on-chain.*
