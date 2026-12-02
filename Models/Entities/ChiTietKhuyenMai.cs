using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ChiTietKhuyenMai
{
    public string MaChiTietKm { get; set; } = null!;

    public string MaKhuyenMai { get; set; } = null!;

    public string? MaMon { get; set; }

    public decimal? GiamGia { get; set; }

    public virtual ICollection<ApDungKhuyenMai> ApDungKhuyenMais { get; set; } = new List<ApDungKhuyenMai>();

    public virtual Marketing MaKhuyenMaiNavigation { get; set; } = null!;

    public virtual ThucDon? MaMonNavigation { get; set; }
}
