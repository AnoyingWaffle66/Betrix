using AutoMapper;

namespace PlacementGameService;

public class UseMapper : Profile
{
    public UseMapper()
    {
        CreateMap<CreateDTO, PlacementGame>();
    }

}
