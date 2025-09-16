-- Query to find error logs for product 12213 in warehouse C52
SELECT TOP 10 
    FechaCreacion,
    Nombre,
    Tipo,
    DetalleLog,
    ResponseLog,
    Actualizado,
    URL,
    CO_ITEM,
    NU_CORR
FROM 
    VtexEcommerceRespons WITH(NOLOCK)
WHERE 
    NU_CORR = 12213 
    AND URL LIKE '%C52%'
    AND Tipo = 'ERROR'
ORDER BY 
    FechaCreacion DESC;
