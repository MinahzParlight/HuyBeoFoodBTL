namespace HuyBeo.Order.Business.DTOs.Menu;

public class MenuItemDto
{
    public int MonAnId { get; set; }
    public string TenMon { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public decimal DonGia { get; set; }
    public string? HinhAnhUrl { get; set; }
    public bool ConHang { get; set; }
}

public class MenuCategoryDto
{
    public string TenDanhMuc { get; set; } = string.Empty;
    public List<MenuItemDto> Items { get; set; } = new();
}
