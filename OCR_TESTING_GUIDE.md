# MedConnect OCR Advanced Features - Testing Guide

## Quick Start Testing

### Prerequisites
- MedConnect.API running on `http://localhost:5000`
- Sample images ready (consultation notes, lab results, prescriptions)

---

## 1. Test Response Caching

### Test Cache MISS (First Upload)
```powershell
# Upload an image for the first time
curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg" `
  -o response1.json

# Check response - should show:
# "fromCache": false
# "imageHash": "3a5f7b2c..." (note this hash)
# Processing time: 7-27 seconds
```

### Test Cache HIT (Duplicate Upload)
```powershell
# Upload the SAME image again
curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg" `
  -o response2.json

# Check response - should show:
# "fromCache": true
# "imageHash": "3a5f7b2c..." (same hash as before)
# Processing time: <100ms (instant!)
```

### Verify Cache Behavior
```powershell
# Compare the two JSON files
# Data should be identical except:
# - response1.json: "fromCache": false
# - response2.json: "fromCache": true
```

**Expected Results:**
- ✅ First upload takes 7-27 seconds (Vertex AI processing)
- ✅ Second upload returns instantly (<100ms)
- ✅ Both responses have identical extracted data
- ✅ `imageHash` is the same for both

---

## 2. Test Batch Processing

### Single Batch Request (3 Images)
```powershell
curl -X POST http://localhost:5000/api/ocr/batch/consultation `
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg" `
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons2.jpg" `
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons3.jpg" `
  -o batch_response.json
```

### Batch with Duplicate Images (Test Cache)
```powershell
# Upload batch including a duplicate from Test #1
curl -X POST http://localhost:5000/api/ocr/batch/consultation `
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons1.jpg" `  
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons2.jpg" `
  -F "images=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\cons2.jpg" `
  -o batch_with_cache.json

# Check response - should show:
# "totalImages": 3
# "successCount": 3
# "cacheHits": 1 (the duplicate image)
# results[0].fromCache: true
# results[1].fromCache: false
# results[2].fromCache: false
```

### Maximum Batch Size Test
```powershell
# Test with 10 images (maximum allowed)
curl -X POST http://localhost:5000/api/ocr/batch/lab-result `
  -F "images=@lab1.jpg" `
  -F "images=@lab2.jpg" `
  -F "images=@lab3.jpg" `
  -F "images=@lab4.jpg" `
  -F "images=@lab5.jpg" `
  -F "images=@lab6.jpg" `
  -F "images=@lab7.jpg" `
  -F "images=@lab8.jpg" `
  -F "images=@lab9.jpg" `
  -F "images=@lab10.jpg" `
  -o batch_max.json

# Try with 11 images (should fail)
# Expected: HTTP 400 - "Maximum 10 images per batch request"
```

**Expected Results:**
- ✅ Batch processing succeeds for ≤10 images
- ✅ Parallel processing (all images process simultaneously)
- ✅ Cache hits counted correctly
- ✅ Individual failures don't block entire batch
- ❌ Batch fails with 400 error for >10 images

---

## 3. Test PDF Export

### Step 1: Process an Image
```powershell
# Upload and note the imageHash from response
curl -X POST http://localhost:5000/api/ocr/prescription `
  -F "image=@E:\DEVELOPMENT\WEBSITE\ENSATE\INHOUSE\Digital Health App\MedConnect\testfiles\presc1.jpg" `
  -o prescription_result.json

# Extract imageHash from JSON
# Example: "imageHash": "7f3b5a9c2d4e6f8a1b3c5d7e9f0a2b4c"
```

### Step 2: Export to PDF
```powershell
# Replace {imageHash} with actual hash from Step 1
$imageHash = "08c6ded5285700e1389bc210c08d7a65ff274970eda31eab2df86b9baf7a9694"

curl -X GET "http://localhost:5000/api/ocr/export/prescription/$imageHash/pdf" `
  -o prescription_export.html

# Open the HTML file in browser to view
Start-Process prescription_export.html
```

### Test All Document Types
```powershell
# Consultation PDF
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$consultationHash/pdf" `
  -o consultation.html

# Lab Result PDF
curl -X GET "http://localhost:5000/api/ocr/export/lab-result/$labHash/pdf" `
  -o lab_result.html

# Prescription PDF
curl -X GET "http://localhost:5000/api/ocr/export/prescription/$prescriptionHash/pdf" `
  -o prescription.html
```

### Test Invalid Hash (404)
```powershell
# Try exporting with non-existent hash
curl -X GET "http://localhost:5000/api/ocr/export/consultation/invalid-hash-12345/pdf"

# Expected: HTTP 404 - "OCR result not found. Please process the image first."
```

**Expected Results:**
- ✅ PDF exports successfully for processed images
- ✅ HTML file contains formatted report with extracted data
- ✅ Watermark shows generation timestamp
- ❌ Returns 404 for non-existent imageHash

---

## 4. Test HL7 FHIR Export

### Export Consultation to FHIR
```powershell
# Use imageHash from previous test
$imageHash = "a5a55da5d3c05655a683b18e7ccb33e44494cf5441a82359e8ea8a9cc7bec5ff"
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$imageHash/fhir" `
  -o consultation_fhir.json

# Verify FHIR format
Get-Content consultation_fhir.json | ConvertFrom-Json
```

### Verify FHIR Structure
```powershell
# Check for required FHIR R4 fields
$fhir = Get-Content consultation_fhir.json | ConvertFrom-Json

# Should contain:
$fhir.resourceType     # "Encounter"
$fhir.status           # "finished"
$fhir.subject.display  # Patient name
$fhir.period.start     # Visit date
$fhir.reasonCode       # Diagnosis array
```

### Export All Types to FHIR
```powershell
# Lab Result → DiagnosticReport
curl -X GET "http://localhost:5000/api/ocr/export/lab-result/$labHash/fhir" `
  -H "Accept: application/fhir+json" `
  -o lab_fhir.json

# Prescription → MedicationRequest Bundle
curl -X GET "http://localhost:5000/api/ocr/export/prescription/$prescriptionHash/fhir" `
  -H "Accept: application/fhir+json" `
  -o prescription_fhir.json
```

**Expected Results:**
- ✅ FHIR JSON is valid and properly formatted
- ✅ Content-Type: `application/fhir+json`
- ✅ Consultation → Encounter resource
- ✅ Lab Result → DiagnosticReport resource
- ✅ Prescription → MedicationRequest bundle

---

## 5. Test Health Check

### Check Service Status
```powershell
curl -X GET http://localhost:5000/api/ocr/health | ConvertFrom-Json
```

**Expected Response:**
```json
{
  "status": "healthy",
  "service": "Gemini OCR",
  "timestamp": "2025-01-15T10:30:00.123Z",
  "features": [
    "consultation_extraction",
    "lab_result_extraction",
    "prescription_extraction",
    "batch_processing",
    "response_caching",
    "pdf_export",
    "fhir_export"
  ]
}
```

---

## 6. Performance Testing

### Measure Cache Performance
```powershell
# Test 1: First upload (no cache)
Measure-Command {
  curl -X POST http://localhost:5000/api/ocr/consultation `
    -F "image=@test.jpg" `
    -o result1.json
}
# Expected: 7-27 seconds

# Test 2: Duplicate upload (with cache)
Measure-Command {
  curl -X POST http://localhost:5000/api/ocr/consultation `
    -F "image=@test.jpg" `
    -o result2.json
}
# Expected: <100ms (99% faster!)
```

### Measure Batch Processing Speedup
```powershell
# Sequential processing (5 images one by one)
Measure-Command {
  1..5 | ForEach-Object {
    curl -X POST http://localhost:5000/api/ocr/consultation `
      -F "image=@image$_.jpg" `
      -o result$_.json
  }
}
# Expected: ~75 seconds (5 images × 15 seconds average)

# Parallel batch processing
Measure-Command {
  curl -X POST http://localhost:5000/api/ocr/batch/consultation `
    -F "images=@image1.jpg" `
    -F "images=@image2.jpg" `
    -F "images=@image3.jpg" `
    -F "images=@image4.jpg" `
    -F "images=@image5.jpg" `
    -o batch_result.json
}
# Expected: ~15 seconds (5x faster!)
```

---

## 7. Error Handling Tests

### Test Invalid File Types
```powershell
# Try uploading a text file
curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@document.txt"

# Expected: HTTP 400 - "Invalid file type"
```

### Test File Size Limit
```powershell
# Try uploading file >10MB
curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@huge_image_15mb.jpg"

# Expected: HTTP 400 - "File size exceeds 10MB limit"
```

### Test Missing Image
```powershell
curl -X POST http://localhost:5000/api/ocr/consultation

# Expected: HTTP 400 - "No image file provided"
```

### Test Batch Size Limit
```powershell
# Try uploading 11 images (exceeds limit)
curl -X POST http://localhost:5000/api/ocr/batch/consultation `
  -F "images=@image1.jpg" `
  ... (11 files total)

# Expected: HTTP 400 - "Maximum 10 images per batch request"
```

---

## 8. Integration Test Workflow

### Complete End-to-End Test
```powershell
# 1. Upload consultation image
$response = curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@consultation.jpg" | ConvertFrom-Json

$imageHash = $response.imageHash

# 2. Verify cache (re-upload same image)
$cached = curl -X POST http://localhost:5000/api/ocr/consultation `
  -F "image=@consultation.jpg" | ConvertFrom-Json

# Verify: $cached.fromCache -eq $true

# 3. Export to PDF
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$imageHash/pdf" `
  -o consultation.html

# 4. Export to FHIR
curl -X GET "http://localhost:5000/api/ocr/export/consultation/$imageHash/fhir" `
  -o consultation_fhir.json

# 5. Batch process multiple images
curl -X POST http://localhost:5000/api/ocr/batch/consultation `
  -F "images=@consultation.jpg" `  # Should hit cache
  -F "images=@new_consultation.jpg" `
  -o batch.json

# 6. Check health
curl -X GET http://localhost:5000/api/ocr/health
```

---

## 9. Swagger UI Testing

### Open Swagger Documentation
```powershell
# Start the API and open Swagger UI
Start-Process "http://localhost:5000/swagger"
```

### Test via Swagger UI
1. Navigate to **OCR** section
2. Test **POST /api/ocr/consultation**
   - Click "Try it out"
   - Upload image file
   - Execute and note `imageHash`
3. Test **GET /api/ocr/export/consultation/{imageHash}/pdf**
   - Paste the imageHash
   - Execute and download PDF
4. Test **POST /api/ocr/batch/consultation**
   - Upload multiple images
   - Verify batch response

---

## 10. Monitoring & Logs

### Check Application Logs
```powershell
# Watch logs in real-time (if using Serilog file sink)
Get-Content -Path "logs\medconnect-api.log" -Wait -Tail 20
```

### Key Log Messages to Look For
```
✅ "Processing consultation image with hash: 3a5f..."
✅ "Cache HIT for image hash: 3a5f... (saved processing time)"
✅ "Returning cached consultation result"
✅ "Selected gemini-2.5-flash for consultation (complexity: 0.42)"
✅ "Batch item 2: Cache HIT"
✅ "Exported consultation to FHIR format"
```

---

## Test Results Checklist

- [ ] Cache MISS: First upload takes 7-27 seconds
- [ ] Cache HIT: Duplicate upload returns instantly (<100ms)
- [ ] Batch processing: Successfully processes ≤10 images in parallel
- [ ] PDF export: Generates HTML report with extracted data
- [ ] FHIR export: Returns valid HL7 FHIR R4 JSON
- [ ] Health check: Returns service status with all features listed
- [ ] Error handling: Rejects invalid files, oversized files, batch limit exceeded
- [ ] Performance: Batch processing is ~5x faster than sequential
- [ ] Cache statistics: Batch response shows correct cacheHits count

---

## Troubleshooting

### Issue: Cache Not Working
**Symptoms:** `fromCache` always false, even for duplicate images

**Solutions:**
- Check `appsettings.json` has `OCRCache` configuration
- Verify `AddMemoryCache()` is registered in Program.cs
- Check logs for "Cache HIT" messages
- Ensure images are byte-for-byte identical

### Issue: Batch Request Fails
**Symptoms:** HTTP 400 error on batch endpoint

**Solutions:**
- Verify you're sending `List<IFormFile>` (multiple files with same parameter name)
- Check batch size ≤10 images
- Verify each file is valid image type
- Check Content-Type is `multipart/form-data`

### Issue: Export Returns 404
**Symptoms:** Export endpoint returns "OCR result not found"

**Solutions:**
- Verify imageHash is correct (copy from OCR response)
- Check cache hasn't expired (default 24 hours)
- Process image first before attempting export
- Check for typos in imageHash

### Issue: Slow Performance
**Symptoms:** All requests take 7-27 seconds, even duplicates

**Solutions:**
- Verify cache service is injected correctly
- Check memory cache isn't full (restart API)
- Confirm SHA-256 hashing is working (check logs)
- Verify `GetCachedResultAsync` is called before OCR processing

---

## Next Steps After Testing

1. **Enable JWT Authorization**
   - Uncomment `[Authorize]` attributes in OcrController
   - Test with valid JWT tokens

2. **Production Deployment**
   - Replace in-memory cache with Redis
   - Enable HTTPS
   - Configure production Vertex AI credentials

3. **Monitoring Setup**
   - Add Application Insights or Prometheus
   - Track cache hit rate metrics
   - Monitor batch processing throughput

4. **Integration Testing**
   - Write automated tests using xUnit
   - Add Postman collection for regression testing
   - Set up CI/CD pipeline

---

**Happy Testing! 🚀**

For issues or questions, refer to:
- Main documentation: `OCR_ADVANCED_FEATURES_SUMMARY.md`
- Improvements guide: `OCR_IMPROVEMENTS_SUMMARY.md`
- Technical reference: `MedConnect_Technical_Reference.md`
