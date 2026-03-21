"""
VerifyShot — Crypto Service (FastAPI)
Handles SHA-256 hashing and certificate generation.
"""

from fastapi import FastAPI, UploadFile, File, Form
from fastapi.middleware.cors import CORSMiddleware
from datetime import datetime, timezone
import hashlib
import json
import uuid

app = FastAPI(title="VerifyShot Crypto Service", version="1.0.0")

# Allow CORS from frontend
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


@app.get("/")
def health():
    return {"status": "ok", "service": "crypto-python"}


@app.post("/crypto/sha256")
async def compute_hash(
    file: UploadFile = File(...),
    evidence_id: str = Form(None),
    capture_method: str = Form("live_web_capture"),
    evidence_type: str = Form("photo"),
    geo_lat: float = Form(None),
    geo_lon: float = Form(None),
    geo_accuracy: float = Form(None),
):
    """
    Receives a file, computes SHA-256 hash, and returns a certificate.
    """
    # Read file contents
    contents = await file.read()

    # Compute SHA-256
    sha256_hash = hashlib.sha256(contents).hexdigest()

    # Generate evidence ID if not provided
    if not evidence_id:
        evidence_id = f"VS-{uuid.uuid4().hex[:8].upper()}"

    # Server timestamp (UTC)
    created_at_utc = datetime.now(timezone.utc).isoformat()

    # Build geo object
    geo = None
    if geo_lat is not None and geo_lon is not None:
        geo = {
            "lat": geo_lat,
            "lon": geo_lon,
            "accuracy": geo_accuracy,
        }

    # Build certificate
    certificate = {
        "version": "1.0",
        "evidence_id": evidence_id,
        "sha256": sha256_hash,
        "created_at_utc": created_at_utc,
        "type": evidence_type,
        "capture_method": capture_method,
        "file_name": file.filename,
        "file_size_bytes": len(contents),
        "content_type": file.content_type,
        "geo": geo,
    }

    return {
        "sha256": sha256_hash,
        "evidence_id": evidence_id,
        "created_at_utc": created_at_utc,
        "certificate": certificate,
    }


@app.post("/crypto/verify")
async def verify_hash(
    file: UploadFile = File(...),
    expected_hash: str = Form(...),
):
    """
    Receives a file and an expected hash.
    Returns whether they match (MATCH / MISMATCH).
    """
    contents = await file.read()
    computed_hash = hashlib.sha256(contents).hexdigest()

    match = computed_hash == expected_hash.lower().strip()

    return {
        "computed_hash": computed_hash,
        "expected_hash": expected_hash.lower().strip(),
        "match": match,
        "status": "MATCH — ORIGINAL / NOT MODIFIED" if match else "MISMATCH — MODIFIED / DIFFERENT FILE",
    }


if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8001)
