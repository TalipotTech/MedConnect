# Check refinement history for a prescription to see if original data can be recovered
# This script connects to MongoDB and checks the refinement history

$prescriptionId = "6961c3691c68757eebd1563d"

Write-Host "Checking prescription $prescriptionId in MongoDB..." -ForegroundColor Cyan

# Connect to MongoDB and query
$mongoConnection = "mongodb+srv://medconnect-user:your-password@cluster.mongodb.net/medconnect"

Write-Host @"

To check the prescription data manually:
1. Open MongoDB Compass or mongo shell
2. Connect to your MongoDB instance
3. Run this query:

db.prescriptions.findOne({ _id: "$prescriptionId" })

Look for:
- 'medicines' array - current medicines (may be overwritten)
- 'ocrData.refinementHistory' array - history of refinements with their extracted medicines

If the original scan had more medicines, they may be in the first entry of refinementHistory.
However, if refinements were done on an older version, the original full-scan data may be lost.

Recommendation: Re-scan the prescription to capture all medicines from the full image.

"@ -ForegroundColor Yellow
