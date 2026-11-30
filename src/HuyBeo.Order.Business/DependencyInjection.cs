using Microsoft.Extensions.DependencyInjection;

namespace HuyBeo.Order.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services)
    {
        services.AddMemoryCache();
        // Đăng ký OrderService, MenuCacheService tại đây
        // services.AddScoped<Interfaces.IOrderService, Services.OrderService>();
        return services;
    }
}