namespace UserService;

using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;

[Route("/")]
[ApiController]
public class UserHTTPController : ControllerBase
{
    private readonly UserServiceDBContext _dbContext;

    private readonly IMapper _mapper;

    private readonly IConfiguration _config;

    public UserHTTPController(UserServiceDBContext dbContext, IMapper mapper, IConfiguration config)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _config = config;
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

    [HttpPost]
    [Route("Login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO loginInfo)
    {
        if (String.IsNullOrEmpty(loginInfo.Username) && String.IsNullOrEmpty(loginInfo.Email)) return StatusCode(400, "Missing Username or Password");
        User? user;
        try
        {
            user = await _dbContext.Users.FirstOrDefaultAsync(u => (u.Username == loginInfo.Username || u.Email == loginInfo.Email) && u.Password == Utils.GetHashedString(loginInfo.Password));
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

        if (user == null) return StatusCode(401);
        Console.WriteLine($"here: {_config["JWT_KEY"]}, {_config["JWT_ISSUER"]}, {_config["JWT_AUDIENCE"]}");
        
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT_KEY"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(ClaimTypes.Role, user.Role),
        };


        var token = new JwtSecurityToken(
            issuer: _config["JWT_ISSUER"],
            audience: _config["JWT_AUDIENCE"],
            claims: claims,
            expires: loginInfo.RememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddHours(10),
            signingCredentials: creds
        );

        return StatusCode(201, new JwtSecurityTokenHandler().WriteToken(token));

    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Test()
    {
        IActionResult result = new StatusCodeResult(200);
        return await Task.FromResult(result);
    }
}
