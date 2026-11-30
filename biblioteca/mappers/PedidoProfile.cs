using AutoMapper;

namespace biblioteca.mappers
{
    public class PedidoProfile : Profile
    {
        public PedidoProfile()
        {
            CreateMap<clases.DetallePedido, dtos.pedido.DetallePedidoDto>()
                .ForMember(dest => dest.ProductoId, opt => opt.MapFrom(src => src.ProductoId ?? 0));

            CreateMap<clases.PedidoEstadoHistorial, dtos.pedido.PedidoHistorialDto>()
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.Estado.ToString()))
                .ForMember(dest => dest.Actor, opt => opt.MapFrom(src => src.Actor.ToString()));

            CreateMap<clases.Pedido, dtos.pedido.PedidoDto>()
                .ForMember(dest => dest.Numero, opt => opt.MapFrom(src => "#" + src.Id.ToString("D6")))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.Estado.ToString()))
                .ForMember(dest => dest.NombreCliente, opt => opt.MapFrom(src => src.Usuario != null ? src.Usuario.Nombre : string.Empty))
                .ForMember(dest => dest.EmailCliente, opt => opt.MapFrom(src => src.Usuario != null ? src.Usuario.Email : src.EmailContacto ?? string.Empty))
                .ForMember(dest => dest.TelefonoCliente, opt => opt.MapFrom(src => src.Usuario != null && !string.IsNullOrWhiteSpace(src.Usuario.Telefono) ? src.Usuario.Telefono : src.TelefonoContacto));

            CreateMap<clases.Pedido, dtos.pedido.PedidoClienteDto>()
                .ForMember(dest => dest.Numero, opt => opt.MapFrom(src => "#" + src.Id.ToString("D6")))
                .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.Estado.ToString()));
        }
    }
}
