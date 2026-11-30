using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using MIA_API_4LR.Mapping;

namespace MIA_API_4LR.Tests.Unit.Infrastructure;

internal static class TestMapper
{
    private static readonly Lazy<IMapper> Mapper = new(() =>
    {
        var configuration = new MapperConfiguration(
            config => config.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);

        return configuration.CreateMapper();
    });

    public static IMapper Instance => Mapper.Value;
}
