using Microsoft.EntityFrameworkCore;

namespace Laranet.Tests.Unit.DependencyInjection.Fixtures;

public interface IUserRepository;
public sealed class UserRepository : IUserRepository;

public interface IUserService;
public sealed class UserService(IUserRepository repository) : IUserService
{
    public IUserRepository Repository => repository;
}

public sealed class CustomUserService : IUserService;

public interface ISingletonService;
public sealed class SingletonService : ISingletonService;

public interface IFakeRepository;
public sealed class FakeRepository : DbContext, IFakeRepository;

public sealed class Order;
public interface IValidator<T>;
public interface IOrderValidatorService;
public sealed class OrderValidatorService : IOrderValidatorService, IValidator<Order>;
