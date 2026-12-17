using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using CoffeManagement.Interfaces.Photo;
using CoffeManagement.Models.Entities;
using Microsoft.Extensions.Options;

namespace CoffeManagement.Services
{
	public class PhotoService : IPhotoService
	{
		private readonly CloudinarySettings _cloudinarySettings;
		private readonly Cloudinary _cloudinary;
		public PhotoService(IOptions<CloudinarySettings> config)
		{
			var acc = new Account(config.Value.CloudName, config.Value.ApiKey, config.Value.ApiSecret);
			_cloudinary = new Cloudinary(acc);
		}
		



		/// <summary>
		/// Upload ảnh
		/// </summary>
		/// <param name="file"></param>
		/// <param name="folder"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		public async Task<(string Url, string PublicId)> UploadPhotoAsync(IFormFile file, string folder = "employees", CancellationToken cancellationToken = default)
		{
			await using var stream = file.OpenReadStream(); // Mở luồng stream để gửi ảnh
			var uploadParams = new ImageUploadParams
			{
				File = new FileDescription(file.FileName, stream),
				Folder = folder,
				Transformation = new Transformation().Height(500).Width(500).Crop("fill").Gravity("face")
			};
			var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
			if (result.Error !=null)
			{
				throw new Exception(result.Error.Message);
			}
			return (result.SecureUrl.ToString(), result.PublicId);
		}





		/// <summary>
		/// Xóa ảnh
		/// </summary>
		/// <param name="publicId"></param>
		/// <returns></returns>
		public async Task DeleteImageAsync(string publicId)
		{
			await _cloudinary.DestroyAsync(new DeletionParams(publicId));
		}
	}
}
