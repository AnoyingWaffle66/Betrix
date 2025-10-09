namespace UserService;

using AutoMapper;

public class UserMapper : Profile
{
    public UserMapper()
    {
        CreateMap<RegisterDTO, User>();
    }

}
