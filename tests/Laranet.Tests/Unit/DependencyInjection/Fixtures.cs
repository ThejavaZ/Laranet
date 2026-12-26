using Microsoft.EntityFrameworkCore;

namespace Laranet.Tests.Unit.DependencyInjection.Fixtures;

public interface IStudentRepository;
public sealed class StudentRepository : IStudentRepository;

public interface IStudentService;
public sealed class StudentService(IStudentRepository repository) : IStudentService
{
    public IStudentRepository Repository => repository;
}

public sealed class CustomStudentService : IStudentService;

public interface ISingletonService;
public sealed class SingletonService : ISingletonService;

public interface IFakeRepository;
public sealed class FakeRepository : DbContext, IFakeRepository;

public sealed class Order;
public interface IValidator<T>;
public interface IOrderValidatorService;
public sealed class OrderValidatorService : IOrderValidatorService, IValidator<Order>;
