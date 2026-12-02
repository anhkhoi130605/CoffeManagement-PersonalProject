using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ThongTinDatBan
{
    public string MaDatBan { get; set; } = null!;

    public string KhachHang { get; set; } = null!;

    public string SoDienThoai { get; set; } = null!;

    public DateOnly Ngay { get; set; }

    public TimeOnly Gio { get; set; }

    public string? MaBan { get; set; }

    public virtual Ban? MaBanNavigation { get; set; }
}
