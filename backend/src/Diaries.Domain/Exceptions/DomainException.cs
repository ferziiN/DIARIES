namespace Diaries.Domain.Exceptions;

// Exceção base para violações de regra de negócio no domínio, convertida pela API em HTTP 400 (Bad Request).
public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string message, string code = "domain_error") : base(message)
    {
        Code = code;
    }
}

// Exceção lançada quando o usuário não tem permissão sobre um recurso ou quando o Locker bloqueia o acesso (HTTP 403).
public sealed class ForbiddenDomainException : DomainException
{
    public ForbiddenDomainException(string message, string code = "forbidden") : base(message, code) { }
}

// Exceção lançada quando a entidade solicitada não existe (HTTP 404).
public sealed class NotFoundDomainException : DomainException
{
    public NotFoundDomainException(string message, string code = "not_found") : base(message, code) { }
}

// Exceção lançada em conflitos de unicidade ou estado duplicado, como e-mail já cadastrado ou vínculo já existente (HTTP 409).
public sealed class ConflictDomainException : DomainException
{
    public ConflictDomainException(string message, string code = "conflict") : base(message, code) { }
}
