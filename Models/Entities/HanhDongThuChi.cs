using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class HanhDongThuChi
{
    public int MaHanhDong { get; set; }

    public string? TenHanhDong { get; set; }

    public string? MoTa { get; set; }

    public decimal? GiaTri { get; set; }

    public int? MaThu { get; set; }

    public int? MaChi { get; set; }

    public virtual ICollection<NganSach> NganSaches { get; set; } = new List<NganSach>();
}
