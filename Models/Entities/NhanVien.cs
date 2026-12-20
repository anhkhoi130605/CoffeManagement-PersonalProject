using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using static CoffeManagement.Models.Entities.Enum.UserEnum;

namespace CoffeManagement.Models.Entities;

public partial class NhanVien
{
    public Guid MaNhanVien { get; set; }

    public string? HoVaTen { get; set; } = null!;

    public string? DiaChi { get; set; }

    public string? SoDienThoai { get; set; }

    public string TenDangNhap { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

	public string? AvatarUrl { get; set; }
	public string? AvatarPublicId { get; set; }

	public string? MaChucVu { get; set; }
	[Timestamp]
	public byte[] RowVersion { get; set; } = Array.Empty<byte>();

	public DateTime? KhoaDenLuc { get; set; }
    public ISActive IsActive { get; set; }
    public int SoLanDangNhapSai { get; set; } = 0;
	public virtual ICollection<CaiDatInAn> CaiDatInAns { get; set; } = new List<CaiDatInAn>();

    public virtual ICollection<ChiTietChiTien> ChiTietChiTiens { get; set; } = new List<ChiTietChiTien>();

    public virtual ICollection<ChiTietXuatNhapHang> ChiTietXuatNhapHangs { get; set; } = new List<ChiTietXuatNhapHang>();

    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

    public virtual ICollection<LichSuThaoTacBan> LichSuThaoTacBans { get; set; } = new List<LichSuThaoTacBan>();

    public virtual ChucVu? MaChucVuNavigation { get; set; }

    public virtual ICollection<Marketing> Marketings { get; set; } = new List<Marketing>();

    public virtual ICollection<TrangThietBi> TrangThietBis { get; set; } = new List<TrangThietBi>();
}
