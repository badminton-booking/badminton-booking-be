using MediatR;

namespace be_rallyhubv2.application.common;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>;