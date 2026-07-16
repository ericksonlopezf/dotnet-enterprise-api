using FluentValidation;
using MediatR;
using EricksonLopez.SharedKernel.Results;

namespace EnterpriseApi.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs FluentValidation before the handler.
/// Returns a validation failure Result without invoking the handler if validation fails.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : class
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);

        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0)
            return await next(cancellationToken);

        throw new ValidationException(failures);
    }
}
