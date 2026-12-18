using System.Runtime.CompilerServices;
using Ces_Platform_Server_Side.Interfaces;
using Google.Apis.Drive.v3;
using Google.Apis.Upload;

// drive service from Google.Apis.Drive.v3 package
public class DriveRepository(DriveService driveService) : IDriveRepository
{
    public async Task<(UploadStatus,string)> UploadToDrive(IFormFile file, string folderId) 
    {
        using (var stream = file.OpenReadStream())
        {
            var request = driveService.Files.Create(new()
            {
                MimeType = file.ContentType,
                Name = file.FileName,
                Parents = [folderId],
            },
            stream,
            file.ContentType);

            var result = request.Upload();

            var fileId = request.ResponseBody?.Id??"";

            if(!string.IsNullOrWhiteSpace(fileId))
                await driveService.Permissions.Create(new() { Type = "anyone", Role = "reader" }, fileId).ExecuteAsync();

            return (result.Status, fileId);
        }
    }

    public bool DeleteFromDrive(string fileId)
    {
        driveService.Files.Delete(fileId).Execute();
        return true;
    } 
    public async Task<UploadStatus> UpdateToDrive(IFormFile file,string fileId)
    {
        using (var stream = file.OpenReadStream())
        {
            var request = driveService.Files.Update(new()
            {
                MimeType = file.ContentType,
                Name = file.FileName,
            },
            fileId,
            stream,
            file.ContentType
            );

            var result = await request.UploadAsync();

            return result.Status;
        }

    } 

}