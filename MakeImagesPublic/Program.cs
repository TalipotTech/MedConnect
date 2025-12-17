using System;
using Google.Cloud.Storage.V1;

// Make all existing consultation images public
var bucketName = "medconnect-images-dev";
Console.WriteLine("Creating storage client...");
var storage = StorageClient.Create();

Console.WriteLine($"Making consultation images public in bucket: {bucketName}");
Console.WriteLine();

try
{
    var objects = storage.ListObjects(bucketName, "consultations/");
    int count = 0;
    int errors = 0;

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
            errors++;
        }
    }

    Console.WriteLine();
    Console.WriteLine($"Successfully updated {count} images to be publicly readable.");
    if (errors > 0)
    {
        Console.WriteLine($"Failed to update {errors} images.");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    return 1;
}

return 0;
