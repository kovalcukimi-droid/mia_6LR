using AutoMapper;
using Moq;
using MIA_API_4LR.Repositories;
using MIA_API_4LR.Services;
using MIA_API_4LR.Tests.Unit.Infrastructure;

namespace MIA_API_4LR.Tests.Unit.Services;

public abstract class BookingServiceTestBase
{
    protected BookingServiceTestBase()
    {
        Service = new BookingService(
            BookingRepository.Object,
            ResidentRepository.Object,
            WorkspaceRepository.Object,
            Mapper);
    }

    protected Mock<IBookingRepository> BookingRepository { get; } = new(MockBehavior.Strict);

    protected Mock<IResidentRepository> ResidentRepository { get; } = new(MockBehavior.Strict);

    protected Mock<IWorkspaceRepository> WorkspaceRepository { get; } = new(MockBehavior.Strict);

    protected IMapper Mapper { get; } = TestMapper.Instance;

    protected BookingService Service { get; }
}
