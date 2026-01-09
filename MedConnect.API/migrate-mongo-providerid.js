// MongoDB script to migrate string provider IDs to integer provider IDs
// This assumes you have a provider with code "provider-mvp" in SQL Server
// Run this with: mongosh <connection_string> < migrate-mongo-providerid.js

// Update prescriptions collection
db = db.getSiblingDB('medconnect');

// First, let's check what we have
print("Checking existing prescription documents with string providerId...");
const prescriptionsWithStringId = db.prescriptions.find({ 
    providerId: { $type: "string" } 
}).toArray();

print(`Found ${prescriptionsWithStringId.length} prescriptions with string providerId`);

if (prescriptionsWithStringId.length > 0) {
    print("\nSample documents:");
    prescriptionsWithStringId.slice(0, 3).forEach(doc => {
        print(`  - ID: ${doc._id}, providerId: ${doc.providerId}`);
    });
    
    // For now, let's set string provider IDs to null
    // The API will need to look them up by provider code
    print("\nUpdating prescriptions to set string providerIds to null...");
    const result = db.prescriptions.updateMany(
        { providerId: { $type: "string" } },
        { $set: { providerId: null } }
    );
    print(`Updated ${result.modifiedCount} prescriptions`);
}

// Update sharedWith array in prescriptions
print("\nChecking prescriptions with string providerIds in sharedWith array...");
const prescriptionsWithSharedString = db.prescriptions.find({ 
    "sharedWith.providerId": { $type: "string" } 
}).toArray();

print(`Found ${prescriptionsWithSharedString.length} prescriptions with string providerId in sharedWith`);

if (prescriptionsWithSharedString.length > 0) {
    // This is more complex - we need to update array elements
    prescriptionsWithSharedString.forEach(doc => {
        let modified = false;
        doc.sharedWith.forEach(shared => {
            if (typeof shared.providerId === 'string') {
                // Try to parse as int, otherwise set to null
                const parsed = parseInt(shared.providerId);
                if (!isNaN(parsed)) {
                    shared.providerId = parsed;
                } else {
                    shared.providerId = null; // Will need manual correction
                }
                modified = true;
            }
        });
        
        if (modified) {
            db.prescriptions.updateOne(
                { _id: doc._id },
                { $set: { sharedWith: doc.sharedWith } }
            );
            print(`Updated prescription ${doc._id} sharedWith array`);
        }
    });
}

print("\nMigration complete!");
print("\nNote: String provider IDs have been set to null.");
print("The application will need to handle null provider IDs by looking up providers by code.");
