using Google.Cloud.Storage.V1;

// Make all existing consultation images public
var bucketName = "medconnect-images-dev";
var storage = StorageClient.Create();

Console.WriteLine("Making consultation images public...");

var objects = storage.ListObjects(bucketName, "consultations/");
int count = 0;

foreach (var obj in objects)
{
    try
    {
        storage.UpdateObject(obj, new UpdateObjectOptions
        {
            PredefinedAcl = PredefinedObjectAcl.PublicRead
        });
        Console.WriteLine($"✓ {obj.Name}");
        count++;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ {obj.Name}: {ex.Message}");
    }
}

Console.WriteLine($"\nUpdated {count} images to be publicly readable.");
