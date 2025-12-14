# Vertex AI Gemini OCR Integration - MedConnect

## Overview

This document describes the complete Vertex AI Gemini integration for medical document OCR in the MedConnect application. The service uses Google's Gemini 1.5 Pro model via the Vertex AI REST API to extract structured data from medical images.

## Architecture

### Components

1. **GeminiOcrService** - Core service implementing OCR extraction
2. **OcrController** - REST API endpoints for document processing
3. **CloudStorageService** - Image storage in Google Cloud Storage
4. **Authentication** - Google Application Default Credentials (ADC)

### Flow

```
Mobile App → API Controller → GeminiOcrService → Vertex AI REST API
                ↓                                        ↓
        Cloud Storage                          Structured JSON Response
```

## Configuration

### appsettings.json

```json
{
  "GCP": {
    "ProjectId": "booming-being-472504-s5",
    "Location": "asia-south1",
    "BucketName": "medconnect-images-dev",
    "UseApplicationDefaultCredentials": true
  },
  "VertexAI": {
    "Model": "gemini-1.5-pro-001",
    "FlashModel": "gemini-1.5-flash-001",
    "MaxRetries": 3,
    "Temperature": 0.1
  }
}
```

### Environment Setup

The service uses Application Default Credentials (ADC). Ensure you're authenticated:

```powershell
# Authenticate with Google Cloud
gcloud auth application-default login

# Set project
gcloud config set project booming-being-472504-s5

# Verify credentials
gcloud auth application-default print-access-token
```

## API Endpoints

### 1. Extract Consultation Data

**Endpoint:** `POST /api/ocr/consultation`

**Content-Type:** `multipart/form-data`

**Request:**
```
image: <file> (JPEG, PNG, or WebP, max 10MB)
```

**Response:**
```json
{
  "success": true,
  "data": {
    "document_type": "consultation",
    "ocr_confidence": 0.92,
    "patient_info": {
      "name": "Amit Sharma",
      "age": "35",
      "gender": "M",
      "date_of_visit": "2024-01-15"
    },
    "vitals": {
      "blood_pressure": "120/80",
      "temperature": "98.6",
      "pulse": "72",
      "weight": "70kg",
      "spo2": "98%"
    },
    "chief_complaint": "Fever and cough",
    "symptoms": ["fever", "cough", "body ache"],
    "diagnosis": ["Upper Respiratory Tract Infection"],
    "clinical_notes": "Patient presents with..."
  },
  "imageUrl": "https://storage.googleapis.com/medconnect-images-dev/consultations/guid.jpg",
  "processedAt": "2024-12-13T15:30:00Z"
}
```

### 2. Extract Lab Result Data

**Endpoint:** `POST /api/ocr/lab-result`

**Response:**
```json
{
  "success": true,
  "data": {
    "lab_name": "PathLab Diagnostics",
    "test_date": "2024-01-10",
    "patient_name": "Amit Sharma",
    "parameters": [
      {
        "test_name": "Hemoglobin",
        "value": "14.2",
        "unit": "g/dL",
        "reference_range": "13-17",
        "flag": "Normal"
      }
    ]
  },
  "imageUrl": "...",
  "processedAt": "2024-12-13T15:30:00Z"
}
```

### 3. Extract Prescription Data

**Endpoint:** `POST /api/ocr/prescription`

**Response:**
```json
{
  "success": true,
  "data": {
    "medicines": [
      {
        "drug_name": "Paracetamol",
        "brand_name": "Crocin",
        "strength": "500mg",
        "form": "Tablet",
        "frequency": "1-0-1",
        "duration": "5 days",
        "quantity": "10",
        "instructions": "After food"
      }
    ],
    "additional_instructions": "Rest and plenty of fluids",
    "diet_advice": "Avoid spicy food",
    "follow_up": "If symptoms persist after 5 days"
  },
  "imageUrl": "...",
  "processedAt": "2024-12-13T15:30:00Z"
}
```

### 4. Health Check

**Endpoint:** `GET /api/ocr/health`

**Response:**
```json
{
  "status": "healthy",
  "service": "Gemini OCR",
  "timestamp": "2024-12-13T15:30:00Z",
  "features": [
    "consultation_extraction",
    "lab_result_extraction",
    "prescription_extraction"
  ]
}
```

## Implementation Details

### Authentication

The service uses Google Application Default Credentials:

```csharp
private async Task<string> GetAccessTokenAsync()
{
    var credential = await GoogleCredential.GetApplicationDefaultAsync();
    
    if (credential.IsCreateScopedRequired)
    {
        credential = credential.CreateScoped("https://www.googleapis.com/auth/cloud-platform");
    }
    
    var token = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
    return token;
}
```

### Vertex AI REST API Call

```csharp
var endpoint = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{_model}:generateContent";

var requestBody = new
{
    contents = new[]
    {
        new
        {
            role = "user",
            parts = new object[]
            {
                new { text = systemPrompt },
                new { text = userPrompt },
                new
                {
                    inline_data = new
                    {
                        mime_type = "image/jpeg",
                        data = base64Image
                    }
                }
            }
        }
    },
    generation_config = new
    {
        temperature = 0.1,
        top_p = 0.95,
        top_k = 40,
        max_output_tokens = 8192,
        response_mime_type = "application/json"
    }
};
```

### Error Handling & Retries

The service implements exponential backoff retry logic:

```csharp
while (retryCount < _maxRetries)
{
    try
    {
        // Make API call
        return result;
    }
    catch (Exception ex)
    {
        retryCount++;
        if (retryCount < _maxRetries)
        {
            var delayMs = (int)Math.Pow(2, retryCount) * 1000; // 2s, 4s, 8s
            await Task.Delay(delayMs);
        }
    }
}
```

### Response Parsing

The service extracts JSON from Gemini's response and handles markdown code blocks:

```csharp
private T ParseVertexAIResponse<T>(string responseJson)
{
    // Navigate: candidates[0].content.parts[0].text
    var extractedText = GetTextFromResponse(responseJson);
    
    // Clean markdown (```json ... ```)
    extractedText = CleanJsonResponse(extractedText);
    
    // Deserialize to typed object
    return JsonSerializer.Deserialize<T>(extractedText);
}
```

## Testing

### Using Swagger UI

1. Start the application:
   ```powershell
   dotnet run
   ```

2. Navigate to: `https://localhost:5001/swagger`

3. Test the `/api/ocr/consultation` endpoint:
   - Click "Try it out"
   - Upload a consultation note image
   - Execute and view results

### Using PowerShell

```powershell
# Test consultation OCR
$imagePath = "C:\path\to\consultation.jpg"
$uri = "https://localhost:5001/api/ocr/consultation"

$form = @{
    image = Get-Item -Path $imagePath
}

$response = Invoke-RestMethod -Uri $uri -Method Post -Form $form -SkipCertificateCheck
$response | ConvertTo-Json -Depth 10
```

### Using curl

```bash
curl -X POST "https://localhost:5001/api/ocr/consultation" \
  -H "Content-Type: multipart/form-data" \
  -F "image=@consultation.jpg" \
  -k | jq
```

## Performance Considerations

### Response Times

- **Fast response:** 2-5 seconds for simple documents
- **Average response:** 5-10 seconds for complex handwritten notes
- **Timeout:** 120 seconds maximum

### Cost Optimization

1. **Image Preprocessing:**
   - Compress images before upload (< 1MB recommended)
   - Use JPEG format for photos
   - Use PNG for scanned documents

2. **Model Selection:**
   - Use `gemini-1.5-pro-001` for complex medical handwriting
   - Use `gemini-1.5-flash-001` for simple typed documents (faster, cheaper)

3. **Caching:**
   - Store OCR results in database to avoid re-processing
   - Cache common prescription formats

### Quota & Limits

- **Gemini 1.5 Pro:** 10 requests/minute (default)
- **Image size:** 10MB maximum
- **Context length:** 2M tokens input

## Security

### HIPAA Compliance

1. **Data Encryption:**
   - Images encrypted in transit (HTTPS/TLS)
   - Images encrypted at rest (Cloud Storage)

2. **Access Control:**
   - JWT authentication required (can be enabled via `[Authorize]` attribute)
   - Role-based access control (RBAC)

3. **Audit Logging:**
   - All OCR requests logged with Serilog
   - Image URLs stored for audit trail

4. **Data Retention:**
   - Configure lifecycle policies on Cloud Storage bucket
   - Automatic deletion after retention period

### Best Practices

1. **Authentication:**
   ```csharp
   [Authorize(Roles = "Doctor,Admin")]
   [HttpPost("consultation")]
   public async Task<IActionResult> ExtractConsultationData(...)
   ```

2. **Input Validation:**
   - File type whitelist
   - File size limits
   - Virus scanning (recommended)

3. **Rate Limiting:**
   ```csharp
   builder.Services.AddRateLimiter(options =>
   {
       options.AddFixedWindowLimiter("ocr", opt =>
       {
           opt.Window = TimeSpan.FromMinutes(1);
           opt.PermitLimit = 10;
       });
   });
   ```

## Monitoring

### Key Metrics

1. **API Response Time**
   ```csharp
   _logger.LogInformation("OCR processing completed in {Duration}ms", stopwatch.ElapsedMilliseconds);
   ```

2. **Error Rate**
   ```csharp
   _logger.LogError(ex, "OCR extraction failed for document type: {Type}", documentType);
   ```

3. **Accuracy**
   - Track `ocr_confidence` scores
   - Monitor user corrections/feedback

### Logging

All operations are logged with structured logging (Serilog):

```json
{
  "Timestamp": "2024-12-13T15:30:00.000Z",
  "Level": "Information",
  "MessageTemplate": "Processing consultation note OCR for file: {FileName} ({Size} bytes)",
  "Properties": {
    "FileName": "consultation.jpg",
    "Size": 1048576,
    "SourceContext": "MedConnect.API.Controllers.OcrController"
  }
}
```

## Troubleshooting

### Common Issues

1. **Authentication Error: "Failed to obtain access token"**
   - **Solution:** Run `gcloud auth application-default login`

2. **Vertex AI Error: "Permission denied"**
   - **Solution:** Enable Vertex AI API in GCP Console
   - Verify service account has `aiplatform.endpoints.predict` permission

3. **Timeout Errors**
   - **Solution:** Increase HttpClient timeout
   - Use smaller images or reduce resolution

4. **Empty OCR Results**
   - **Solution:** Check image quality (blur, contrast)
   - Verify prompt engineering
   - Review Gemini response logs

5. **Rate Limit Exceeded**
   - **Solution:** Implement request queuing
   - Request quota increase from Google

### Debug Mode

Enable detailed logging:

```json
{
  "Logging": {
    "LogLevel": {
      "MedConnect.API.Services.GeminiOcrService": "Debug"
    }
  }
}
```

## Future Enhancements

1. **Batch Processing:** Process multiple images concurrently
2. **Webhooks:** Async processing with callback URLs
3. **Confidence Scoring:** Highlight low-confidence extractions
4. **Multi-language:** Support regional languages (Hindi, Tamil, etc.)
5. **Fine-tuning:** Custom model training for clinic-specific formats
6. **Real-time:** WebSocket streaming for progressive results

## References

- [Vertex AI Gemini API Documentation](https://cloud.google.com/vertex-ai/docs/generative-ai/model-reference/gemini)
- [Google Cloud Authentication](https://cloud.google.com/docs/authentication)
- [Gemini Vision Capabilities](https://cloud.google.com/vertex-ai/docs/generative-ai/multimodal/overview)
- [Best Practices for Medical AI](https://cloud.google.com/solutions/healthcare-life-sciences)

## Support

For issues or questions:
- **GitHub Issues:** [repository]/issues
- **GCP Support:** Cloud Console Support
- **Documentation:** This README and inline code comments
