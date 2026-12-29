using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities;

public partial class NguyenLieu
{
    public string MaNguyenLieu { get; set; } = null!;

    public string TenThanhPhan { get; set; } = null!;

    public string DonViTinh { get; set; } = null!;

    public decimal? KhoiLuongTon { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public virtual ICollection<ChiTietXuatNhapHang> ChiTietXuatNhapHangs { get; set; } = new List<ChiTietXuatNhapHang>();

    public virtual ICollection<DinhLuong> DinhLuongs { get; set; } = new List<DinhLuong>();
}
