using Google.Apis.Upload;

namespace Ces_Platform_Server_Side.Interfaces;

public interface IDriveRepository
{
    public Task<(UploadStatus,string)> UploadToDrive(IFormFile file, string folderId);
    public bool DeleteFromDrive(string fileId);
    public Task<UploadStatus> UpdateToDrive(IFormFile file,string fileId);
}