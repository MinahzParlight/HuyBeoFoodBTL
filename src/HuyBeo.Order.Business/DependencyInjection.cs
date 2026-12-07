using HuyBeo.Order.Business.Interfaces;
using HuyBeo.Order.Business.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HuyBeo.Order.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services)
    {
        services.AddMemoryCache();

        // Đăng ký các Business Services
        services.AddScoped<IMenuCacheService, MenuCacheService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}
