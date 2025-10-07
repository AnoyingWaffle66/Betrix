namespace UserService;

using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[Route("/")]
[ApiController]
public class UserHTTPController : ControllerBase
{
    private readonly UserServiceDBContext _dbContext;

    private readonly IMapper _mapper;

    public UserHTTPController(UserServiceDBContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }
    
    
}
