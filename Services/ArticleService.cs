using Ces_Platform_Server_Side.Interfaces;
using Ces_Platform_Server_Side.Responses;
using Ces_Platform_Server_Side.Exceptions;
using Ces_Platform_Server_Side.Models;
using Ces_Platform_Server_Side.Requests;
using Ces_Platform_Server_Side.FIlters.QueryFilters;
using System.Security.Claims;
using Ces_Platform_Server_Side.Enums;
using Google.Apis.Upload;

namespace Ces_Platform_Server_Side.Services;

public class ArticleService(IArticleRepository repository,
                            ILoggerWrapper<Teacher> logger,
                            IHttpContextAccessor accessor,
                            IDriveRepository driveRepository,
                            IConfiguration configuration,
                            AppDbContext dbContext) : IArticleService 
{
    public async Task<ArticleResponse> CreateArticle(CreateArticleRequest request, CancellationToken ct = default)
    {
        var principal = accessor.HttpContext!.User;

        var username = principal!.FindFirstValue(ClaimTypes.GivenName);
        var userRole = Enum.Parse<UserRole>(principal!.FindFirstValue(ClaimTypes.Role)!);

        var folderId = GetFolderId(configuration);

        var (status, fileId) = await driveRepository.UploadToDrive(request.Thumbnail, folderId);

            if(status != UploadStatus.Completed)
                throw new InvalidOperationException("Error occured while uploading the article thumbnail");

        var thumbnailUrl = Common.GetFileUrl(configuration, fileId);

        var article =  Article.Create(request, thumbnailUrl, fileId, username!);

        if(!await repository.AddArticleAsync(article, ct))
            throw new InvalidOperationException("Error occured while adding the article");

        logger.LogInformation($"تم انشاء مقال جديد بعنوان: {article!.Title} بواسطة: {username} في تاريخ: {article!.CreatedAtUtc}", userRole);

        return ArticleResponse.FromModel(article);
    } 
    
    public async Task UpdateArticle(Guid articleId,UpdateArticleRequest request, CancellationToken ct = default)
    {   
        var principal = accessor.HttpContext!.User;

        var username = principal!.FindFirstValue(ClaimTypes.GivenName);
        var userRole = Enum.Parse<UserRole>(principal!.FindFirstValue(ClaimTypes.Role)!);

        var article = await repository.GetArticleByIdAsync(articleId);

        if(article is null)
            throw new BusinessRuleException("Article not found",StatusCodes.Status404NotFound);

        if(article.IsEqual(request))
            return;

        var status = await driveRepository.UpdateToDrive(request.Thumbnail!, article.ThumbnailId);
        
        if(status != UploadStatus.Completed)
            throw new InvalidOperationException("Error occured while updating the article thumbnail");

        article.Assign(request,username!);
 
        if(!await repository.UpdateArticleAsync(ct))
            throw new InvalidOperationException("Error occured while updating the article");

        logger.LogInformation($"تم تعديل المقال بعنوان: {article!.Title} بواسطة: {username} في تاريخ: {article!.LastModifiedAtUtc}", userRole);

    } 

    public async Task<PagedResult<ArticlePageResponse>> GetPagedArticles(ArticleFilter? filter, CancellationToken ct = default)
    {
         
        
        (int totalCount,var articles) = await repository.GetArticlesPageAsync(filter, ct);

        filter ??= new();

        if(articles is null || !articles.Any()) 
            return PagedResult<ArticlePageResponse>.Create(
            [],
            totalCount,
            filter.Page,
            filter.PageSize);

        var pagedResult = PagedResult<ArticlePageResponse>.Create(
            ArticlePageResponse.FromModels(articles),
            totalCount,
            filter.Page,
            filter.PageSize);

        return pagedResult;
    }
    public async Task<ArticleResponse> GetArticleById(Guid articleId,CancellationToken ct)
    {

        var article = await repository.GetArticleByIdAsync(articleId);

        if(article is null)
        {
            
            throw new BusinessRuleException("Article not found",StatusCodes.Status404NotFound);
        }

        return ArticleResponse.FromModel(article);
    } 

    public async Task DeleteArticle(Guid articleId, CancellationToken ct = default)
    {
        var principal = accessor.HttpContext!.User;

        var username = principal!.FindFirstValue(ClaimTypes.GivenName);
        var userRole = Enum.Parse<UserRole>(principal!.FindFirstValue(ClaimTypes.Role)!);

        var article = await repository.GetArticleByIdAsync(articleId) ?? throw new BusinessRuleException("Article not found", StatusCodes.Status404NotFound);

            using (var transaction = await dbContext.Database.BeginTransactionAsync(ct))
            {

                if (!await repository.DeleteArticleAsync(article, ct))
                    throw new InvalidOperationException("Error occurd while deleting the article");
             
                if(!driveRepository.DeleteFromDrive(article.ThumbnailId))
                    throw new InvalidOperationException("Error occurd while deleting the TestFile");

                transaction.Commit();
            }

        logger.LogInformation($"deleted article {article.Id} by {username} at {DateTime.Now}",userRole);
    }

    public static string GetFolderId(IConfiguration configuration) => configuration["Google:Folders:Articles"]??"";

}
