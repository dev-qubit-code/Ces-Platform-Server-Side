
namespace Ces_Platform_Server_Side.Services;
public static class Common
{
    public static string GetFileUrl(IConfiguration configuration,string fileId) => configuration["Google:UserContentPath"] + fileId??"";
}