using Ces_Platform_Server_Side.Enums;
using Ces_Platform_Server_Side.Requests;
using System.ComponentModel.DataAnnotations.Schema;
namespace Ces_Platform_Server_Side.Models;

public class Note : AuditableEntity
{
    public string Name { get; set; }
    public DateOnly Date { get; set; }
    public string FileId { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public NoteStatus Status { get; set; } = NoteStatus.Pending;
    //fks
    public Guid TeacherId { get; set; }
    public Guid CourseId { get; set; }
    //Navigation
    public Teacher Teacher { get; set; } = null!;
    public Course Course { get; set; } = null!;

    public Note(DateOnly date, string name, string fileUrl, string fileId, Guid courseId, Guid teacherId, string createdBy)
    : base(createdBy)
    {
        Date = date;
        Name = name;
        CourseId = courseId;
        TeacherId = teacherId;
        FileUrl = fileUrl;
        FileId = fileId;
    }

    public static Note Create(CreateNoteRequest requset, string fileUrl,string fileId, string CreatedBy)
    {
        return new Note(requset.Date, requset.Name, fileUrl, fileId, requset.CourseId, requset.TeacherId, CreatedBy);
    }

    public void Assign(UpdateNoteRequest request, string LastModifyBy)
    {
        Name = request.Name;
        Date = request.Date;
        CourseId = request.CourseId;
        TeacherId = request.TeacherId;
        LastModifiedBy = LastModifyBy;
        LastModifiedAtUtc = DateTimeOffset.UtcNow;
    }

    public bool IsEqual(UpdateNoteRequest request) => 
        Name == request.Name &&
        Date == request.Date &&
        CourseId == request.CourseId &&
        TeacherId == request.TeacherId;

}
