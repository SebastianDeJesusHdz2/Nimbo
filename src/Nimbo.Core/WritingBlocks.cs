namespace Nimbo.Core;

public static class WritingBlocks
{
    public static (string Label, string Content)[] For(string format) => format switch
    {
        "Novela" => [
            ("Cambio de escenario","\n* * *\n\n**Lugar · Hora**\n\n"),
            ("Conversación","\n—¿Qué ocurrió?\n\n—Todavía no lo sé —respondió.\n")],
        "Documento" => [
            ("Historial de decisiones","\n| Fecha | Decisión | Motivo |\n|---|---|---|\n| | | |\n"),
            ("Anexo","\n[[Página]]\n### Anexo A\n\n**Fuente** · \n")],
        "Informe" => [
            ("Resumen ejecutivo","\n### Objetivo\n\n### Resultado clave\n\n### Próxima acción\n"),
            ("Variaciones","\n| Indicador | Antes | Después | Cambio |\n|---|---|---|---|\n| | | | |\n")],
        "Artículo" => [
            ("Resumen bilingüe","\n### Resumen\n\n**Palabras clave** · \n\n### Abstract\n\n**Keywords** · \n"),
            ("Protocolo de investigación","\n### Hipótesis\n\n### Muestra\n\n### Método\n\n### Limitaciones\n")],
        "Apuntes" => [
            ("Método Cornell","\n| Pregunta clave | Notas de clase |\n|---|---|\n| | |\n| | |\n\n### Síntesis\n"),
            ("Ejercicio resuelto","\n### Ejercicio\n\n**Datos** · \n\n**Procedimiento** · \n\n> Resultado\n")],
        "CV" => [
            ("Logro cuantificado","\n- Mejoré [indicador] en [porcentaje] mediante [acción].\n"),
            ("Proyecto destacado","\n**Nombre del proyecto** · Año\n\nFunción y herramientas\n\n- Resultado verificable\n")],
        "Carta" => [
            ("Solicitud formal","\n**Asunto** · Solicitud de información\n\nA quien corresponda,\n\nMe dirijo a usted para solicitar \n"),
            ("Copia y distribución","\n**Con copia a** · \n\n**Referencia** · \n")],
        "Propuesta" => [
            ("Matriz de riesgos","\n| Riesgo | Impacto | Mitigación | Responsable |\n|---|---|---|---|\n| | | | |\n"),
            ("Criterios de aceptación","\n### Criterios de aceptación\n\n1. Entrega prevista\n2. Prueba de conformidad\n3. Aprobación\n")],
        "Acta" => [
            ("Votación","\n| Moción | A favor | En contra | Abstenciones |\n|---|---|---|---|\n| | | | |\n"),
            ("Seguimiento de compromisos","\n| Tarea | Responsable | Vencimiento | Estado |\n|---|---|---|---|\n| | | | Pendiente |\n")],
        "Revista" => [
            ("Entrevista","\n**Pregunta**\n\nRespuesta\n\n> Cita destacada\n\n**Pregunta**\n\nRespuesta\n"),
            ("Reseña cultural","\n### Ficha técnica\n\n**Autoría** · \n\n**Año** · \n\n### Nuestra lectura\n\n> Veredicto\n"),
            ("Créditos de edición","\n### Equipo editorial\n\n**Dirección** · \n\n**Fotografía** · \n\n**Arte y diseño** · \n")],
        "Presentación" => [
            ("Problema y solución","\n### Problema\n- Situación actual\n- Consecuencia\n\n### Solución\n- Acción\n- Resultado esperado\n"),
            ("Cierre de presentación","\n### Idea clave\n- Aprendizaje\n\n### Siguiente paso\n- Responsable y fecha\n")],
        _ => []
    };
}
