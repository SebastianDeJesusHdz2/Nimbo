namespace Nimbo.Core;

public static class WritingBlocks
{
    public static (string Label, string Content)[] For(string format) => format switch
    {
        "Novela" => [
            ("Ficha de escena","\n### Escena\n**Punto de vista** · \n**Deseo** · \n**Obstáculo** · \n**Giro** · \n"),
            ("Cambio de escenario","\n* * *\n\n**Lugar · Hora**\n\n"),
            ("Conversación","\n—¿Qué ocurrió?\n\n—Todavía no lo sé —respondió.\n")],
        "Documento" => [
            ("Resumen de cambios","\n| Versión | Fecha | Modificación |\n|---|---|---|\n| | | |\n"),
            ("Historial de decisiones","\n| Fecha | Decisión | Motivo |\n|---|---|---|\n| | | |\n"),
            ("Anexo","\n[[Página]]\n### Anexo A\n\n**Fuente** · \n")],
        "Informe" => [
            ("Registro de riesgos","\n| Riesgo | Impacto | Mitigación |\n|---|---|---|\n| | | |\n"),
            ("Resumen ejecutivo","\n### Objetivo\n\n### Resultado clave\n\n### Próxima acción\n"),
            ("Variaciones","\n| Indicador | Antes | Después | Cambio |\n|---|---|---|---|\n| | | | |\n")],
        "Artículo" => [
            ("Bibliografía","\n### Referencias\n1. Apellido, N. (Año). *Título*. Editorial.\n"),
            ("Resumen bilingüe","\n### Resumen\n\n**Palabras clave** · \n\n### Abstract\n\n**Keywords** · \n"),
            ("Protocolo de investigación","\n### Hipótesis\n\n### Muestra\n\n### Método\n\n### Limitaciones\n")],
        "Apuntes" => [
            ("Tarjeta de estudio","\n### Pregunta\n\n### Respuesta\n\n### Ejemplo\n\n"),
            ("Método Cornell","\n| Pregunta clave | Notas de clase |\n|---|---|\n| | |\n| | |\n\n### Síntesis\n"),
            ("Ejercicio resuelto","\n### Ejercicio\n\n**Datos** · \n\n**Procedimiento** · \n\n> Resultado\n")],
        "CV" => [
            ("Portfolio","\n### Portafolio\n**Proyecto** · \n**Aportación** · \n**Enlace** · \n"),
            ("Logro cuantificado","\n- Mejoré [indicador] en [porcentaje] mediante [acción].\n"),
            ("Proyecto destacado","\n**Nombre del proyecto** · Año\n\nFunción y herramientas\n\n- Resultado verificable\n")],
        "Carta" => [
            ("Firma institucional","\nAtentamente,\n\n**Nombre**\nCargo · Organización\nContacto\n"),
            ("Solicitud formal","\n**Asunto** · Solicitud de información\n\nA quien corresponda,\n\nMe dirijo a usted para solicitar \n"),
            ("Copia y distribución","\n**Con copia a** · \n\n**Referencia** · \n")],
        "Propuesta" => [
            ("Presupuesto detallado","\n| Concepto | Unidades | Precio | Total |\n|---|---|---|---|\n| | | | |\n"),
            ("Matriz de riesgos","\n| Riesgo | Impacto | Mitigación | Responsable |\n|---|---|---|---|\n| | | | |\n"),
            ("Criterios de aceptación","\n### Criterios de aceptación\n\n1. Entrega prevista\n2. Prueba de conformidad\n3. Aprobación\n")],
        "Acta" => [
            ("Registro de votaciones","\n| Acuerdo | A favor | En contra | Abstenciones |\n|---|---|---|---|\n| | | | |\n"),
            ("Votación","\n| Moción | A favor | En contra | Abstenciones |\n|---|---|---|---|\n| | | | |\n"),
            ("Seguimiento de compromisos","\n| Tarea | Responsable | Vencimiento | Estado |\n|---|---|---|---|\n| | | | Pendiente |\n")],
        "Revista" => [
            ("Créditos fotográficos","\n### Créditos\n| Obra | Autoría | Licencia |\n|---|---|---|\n| | | |\n"),
            ("Entrevista","\n**Pregunta**\n\nRespuesta\n\n> Cita destacada\n\n**Pregunta**\n\nRespuesta\n"),
            ("Reseña cultural","\n### Ficha técnica\n\n**Autoría** · \n\n**Año** · \n\n### Nuestra lectura\n\n> Veredicto\n"),
            ("Créditos de edición","\n### Equipo editorial\n\n**Dirección** · \n\n**Fotografía** · \n\n**Arte y diseño** · \n")],
        "Presentación" => [
            ("Preguntas del público","\n### Preguntas\n- ¿Qué falta por resolver?\n- ¿Cuál es el siguiente paso?\n"),
            ("Problema y solución","\n### Problema\n- Situación actual\n- Consecuencia\n\n### Solución\n- Acción\n- Resultado esperado\n"),
            ("Cierre de presentación","\n### Idea clave\n- Aprendizaje\n\n### Siguiente paso\n- Responsable y fecha\n")],
        _ => []
    };
}
