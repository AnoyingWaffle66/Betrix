namespace UserService;

using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Asn1.Iana;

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

    [HttpPost]
    [Route("Register")]
    public async Task<IActionResult> SignUp([FromBody] RegisterDTO registerData)
    {
        if (_dbContext.Users.Any(u => u.Email == registerData.Email || u.Username == registerData.Username)) return StatusCode(409);
        if (!Regex.IsMatch(registerData.Email.Trim(), @"^[^@\s]+@(student\.)?neumont\.edu$", RegexOptions.IgnoreCase)) return StatusCode(422);

        
        return StatusCode(200);

    }
}
