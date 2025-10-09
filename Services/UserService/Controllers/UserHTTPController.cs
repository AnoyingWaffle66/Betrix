namespace UserService;

using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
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
        try
        {
            if (_dbContext.Users.Any(u => u.Email == registerData.Email || u.Username == registerData.Username)) return StatusCode(409, "User exists with given Username or Email");
            if (!Regex.IsMatch(registerData.Email.Trim(), @"^[^@\s]+@(student\.)?neumont\.edu$", RegexOptions.IgnoreCase)) return StatusCode(422, "Email not part of the correct domain");
            if (!Regex.IsMatch(registerData.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$")) return StatusCode(400, "Password does not meet requirements");
        }
        catch (MySqlException e)
        {
            Console.WriteLine(e);
            return StatusCode(500, "Database Error");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);
        }

        User user = _mapper.Map<User>(registerData);

        user.Password = Utils.GetHashedString(user.Password);

        try
        {
            await _dbContext.Users.AddAsync(user);
            await _dbContext.SaveChangesAsync();
            return StatusCode(201);
        }
        catch (MySqlException e)
        {
            Console.WriteLine(e);
            return StatusCode(500, "Database Error");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);
        }

    }

    [HttpGet]
    public async Task<IActionResult> Test()
    {
        IActionResult result = new StatusCodeResult(200);
        return await Task.FromResult(result);
    }
}
