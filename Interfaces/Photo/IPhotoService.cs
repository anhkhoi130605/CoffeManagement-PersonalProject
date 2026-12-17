namespace CoffeManagement.Interfaces.Photo
{
	public interface IPhotoService
	{
		Task<(string Url, string PublicId)> UploadPhotoAsync(IFormFile file, string folder = "employees", CancellationToken cancellationToken = default);
		Task DeleteImageAsync(string publicId);
	}
}
