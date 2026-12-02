using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class CaiDatInAn
{
    public int MaCaiDat { get; set; }

    public string? KhoGiay { get; set; }

    public string? MayIn { get; set; }

    public int? GioiHanIn { get; set; }

    public Guid MaNhanVien { get; set; }

    public virtual NhanVien MaNhanVienNavigation { get; set; } = null!;
}
