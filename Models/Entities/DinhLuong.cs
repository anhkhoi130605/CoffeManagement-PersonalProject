using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class DinhLuong
{
    public string MaMon { get; set; } = null!;

    public string MaNguyenLieu { get; set; } = null!;

    public decimal KhoiLuong { get; set; }

    public string? DonViTinh { get; set; }

    public virtual ThucDon MaMonNavigation { get; set; } = null!;

    public virtual NguyenLieu MaNguyenLieuNavigation { get; set; } = null!;
}
