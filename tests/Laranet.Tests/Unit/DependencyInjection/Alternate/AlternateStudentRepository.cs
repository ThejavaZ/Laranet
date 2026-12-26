using Laranet.Tests.Unit.DependencyInjection.Fixtures;

namespace Laranet.Tests.Unit.DependencyInjection.Alternate;

/// <summary>
/// A second repository with the same conventional name in another namespace, used to
/// exercise ambiguity detection.
/// </summary>
public sealed class StudentRepository : IStudentRepository;
