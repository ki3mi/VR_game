# Guion de voz: Elliot Alderson

**Proyecto:** ANDES-SIM, escenario Centro de datos  
**Proyecto Unity:** VR_game  
**Escena activa revisada por MCP:** Assets/Scenes/DataCenter_VR.unity  
**Fecha de extracción:** 25 de noviembre de 2026

## Alcance y criterio

El personaje aparece como **Elliot Alderson** en el código y la interfaz. Este documento recoge cada texto que el sistema entrega en el panel/historial del mentor mediante MentorPresenter, separado en las secciones que realmente se presentan al jugador. Las instrucciones de consulta de la terminal también se incluyen porque se muestran como mensajes de Elliot.

Las separaciones en blanco del código generan mensajes independientes. Las líneas simples dentro de un mismo párrafo permanecen juntas. El flujo principal es secuencial; las ayudas contextuales, ramas opcionales y textos no usados están identificados aparte.

El guion conserva el texto de referencia para la grabación. El inventario al final documenta qué tomas se vincularon a la escena.

**Cobertura:** 31 guiones identificados para el recorrido correcto. EA-VO-012 se entrega tres veces en una partida normal. Hay 1 guion opcional al silenciar la alarma y 15 variantes contextuales adicionales. Se separan además 3 cadenas que existen en código pero no se muestran en el recorrido actual y el bloque visual de créditos.

## Guion del recorrido principal

### 01 · Bienvenida al equipo

**EA-VO-001 — Presentación**  
Soy Elliot Alderson. Investigaremos una sesión nocturna y probaremos cómo prevenir otro incidente. Los datos del ejercicio son ficticios.

### 02 · Reconstruir el acceso

**EA-VO-002 — Contexto SWIFT**  
SWIFT transmite órdenes de pago. Cuando una orden se envía, su procesamiento aún está pendiente.

**EA-VO-003 — Orientación y llegada a la terminal**  
Arrastra para mirar. Usa «Llévame al objetivo» o toca un destino de teletransporte. Cuando llegues, toca la terminal marcada.

**EA-VO-004 — Contexto de la sesión**  
La sesión empezó el 4 de febrero de 2016 a las 20:36. Los filtros --from y --to delimitan el horario que vamos a revisar.

**EA-VO-005 — Instrucción para consultar accesos**  
Pulsa «Ejecutar» para buscar la sesión de las 20:36. Fíjate en la cuenta, el origen y el segundo factor.

**EA-VO-006 — Interpretación del acceso**  
A las 20:36, la cuenta operador.swift inició sesión fuera de horario y sin segundo factor. Reconocer la cuenta no confirma quién la usó.

### 03 · Observar los envíos

**EA-VO-007 — Envío de órdenes**  
Observa cómo suben las órdenes hasta las 22:06, mientras la impresora sigue apagada.

**EA-VO-008 — Consulta de órdenes**  
Son las 22:06 y hay 36 órdenes. Toca la terminal para comprobar cuáles salieron.

**EA-VO-009 — Instrucción para consultar pagos**  
El filtro sent muestra las órdenes enviadas. Pulsa «Ejecutar» y comprueba la hora y el total.

**EA-VO-010 — Interpretación de los envíos**  
La cola confirma 36 envíos. La impresora estaba apagada, pero el envío siguió. US$951 millones es el monto intentado.

### 04 · Fin de la reconstrucción y evidencias

**EA-VO-011 — Cierre de sesión**  
La sesión terminó a las 03:59 del 5 de febrero. Busca los tres hallazgos de la sala para reconstruir qué ocurrió.

**EA-VO-012 — Búsqueda de evidencias**  
Toca cualquiera de los equipos pendientes. Revisa el hallazgo y pulsa «Guardar evidencia».

Se repite al entrar de nuevo en esta etapa después de guardar cada evidencia que todavía deje hallazgos pendientes.

**EA-VO-013 — Registro local, lectura del hallazgo**  
REGISTRO LOCAL  
001 · 20:36 Inicio de sesión  
005 · 22:06 Cola: 36 órdenes  
008 · 03:59 Cierre de sesión

**EA-VO-014 — Interpretación de los huecos del registro**  
Faltan las entradas 002–004 y 006–007. El salto revela huecos en el registro. Guarda la copia y contrástala con otras fuentes.

**EA-VO-015 — Evidencia de la impresora**  
La impresora está apagada. La cola confirma 36 envíos, aunque no haya comprobantes impresos. Guarda la evidencia.

**EA-VO-016 — Evidencia del switch**  
El switch conecta la terminal con la red local. Guarda su identificación como contexto. Para evaluar una intrusión harían falta registros y configuración de red.

### 05 · Preparar la defensa

**EA-VO-017 — Ir al panel de seguridad**  
Ya tienes las tres evidencias. Toca el panel de seguridad para activar los controles antes de repetir el intento.

**EA-VO-018 — Autenticación multifactor**  
MFA exige un segundo factor, como una llave de seguridad. Actívalo y observa cómo cambia el indicador.

**EA-VO-019 — Política de horario**  
La política permite el acceso de 08:00 a 18:00. Fuera de ese horario, bloquea la sesión y envía una alerta.

**EA-VO-020 — SIEM protegido**  
El SIEM reúne los eventos para investigarlos. Activa la copia central con acceso restringido y protección de integridad.

### 06 · Probar los controles

**EA-VO-021 — Repetir el intento**  
Con los tres controles activos, vuelve a la terminal y repite el intento de las 20:36.

**EA-VO-022 — Acción de intento protegido**  
Pulsa «Simular intento protegido» para repetir el intento de las 20:36.

**EA-VO-023 — Resultado del bloqueo**  
La sesión se bloqueó a las 20:36 con 0 órdenes. La baliza y la alarma avisan del rechazo. El SIEM conserva el evento.

**EA-VO-024 — Silenciar alarma; línea opcional**  
La alarma se silenció. La baliza y el evento del SIEM siguen activos.

Solo aparece si el jugador pulsa «Silenciar alarma».

### 07 · Verificar la evidencia

**EA-VO-025 — Consultar el evento bloqueado**  
Toca la terminal para consultar el evento de bloqueo que quedó registrado en el SIEM.

**EA-VO-026 — Instrucción para consultar el evento**  
El filtro blocked muestra los accesos rechazados. Pulsa «Ejecutar» y revisa el motivo y la hora del bloqueo.

**EA-VO-027 — Interpretación del evento protegido**  
La regla de horario bloqueó el acceso a las 20:36. El SIEM guardó el evento con integridad verificada y acceso restringido.

### 08 · Comparar resultados y cerrar

**EA-VO-028 — Comparación de ejecuciones**  
ATAQUE · EJECUCIÓN PREVIA: 36 órdenes enviadas.  
DEFENSA · EJECUCIÓN ACTUAL: 0 órdenes enviadas.

Los valores salen del expediente guardado. En el recorrido completado esperado son 36 y 0.

**EA-VO-029 — Resumen del expediente**  
Reuniste 3/3 evidencias y completaste 3/3 consultas. Los controles estaban activos antes del segundo intento.

Los contadores son dinámicos y reflejan lo que completó el jugador.

**EA-VO-030 — Repaso de autenticación y autorización**  
MFA verifica un segundo factor. La política de horario decide cuándo se autoriza el acceso y bloquea las sesiones fuera de turno.

**EA-VO-031 — Repaso de observabilidad**  
El SIEM conserva la evidencia del intento. Contrasta siempre los registros con otras fuentes.

**EA-VO-032 — Cierre del caso**  
Caso cerrado. Puedes empezar otro entrenamiento o repetir la prueba protegida con el expediente actual.

**EA-TXT-033 — Créditos en pantalla; no asignados como locución**  
CRÉDITOS  
Entorno y sonidos: ANDES-SIM.  
Unity XR Interaction Toolkit, Simulator y LegacyRuntime: Unity Technologies.

Liberation Sans: Google y Red Hat, SIL OFL 1.1.  
Roboto Mono: Google, Apache 2.0.  
Retrato y asistencia en el desarrollo: OpenAI.

Los créditos aparecen en dos mensajes visuales después de EA-VO-032.

## Ayudas contextuales y variantes

Estas líneas aparecen bajo el nombre de Elliot si el jugador activa el caso indicado. Se incluyen porque son mensajes de mentor, aunque no todas se oyen en una partida lineal correcta.

### Al llegar a un destino de teletransporte o al portal

La frase usa el título del destino. Los rótulos se toman de la escena y del constructor de estaciones:

- **EA-CXT-01A — Portal:** Estás en ENTRAR / CENTRO DE DATOS. Toca el equipo señalado por el marcador.
- **EA-CXT-01B — Entrada:** Estás en ENTRADA. Toca el equipo señalado por el marcador.
- **EA-CXT-01C — Pasillo de racks:** Estás en PASILLO DE RACKS. Toca el equipo señalado por el marcador.
- **EA-CXT-01D — Terminal:** Estás en TERMINAL SWIFT. Toca el equipo señalado por el marcador.
- **EA-CXT-01E — Red:** Estás en RED / SWITCH. Toca el equipo señalado por el marcador.
- **EA-CXT-01F — Impresora:** Estás en IMPRESORA. Toca el equipo señalado por el marcador.
- **EA-CXT-01G — Controles:** Estás en CONTROLES. Toca el equipo señalado por el marcador.

### Al usar «Llévame al objetivo»

La frase nombra el equipo señalado. Estas son las cuatro variantes definidas por los objetivos del recorrido:

- **EA-CXT-02A — Terminal:** Ya estás en la estación. Toca TERMINAL SWIFT para continuar.
- **EA-CXT-02B — Impresora:** Ya estás en la estación. Toca IMPRESORA / APAGADA para continuar.
- **EA-CXT-02C — Switch:** Ya estás en la estación. Toca SWITCH / INFRAESTRUCTURA DE RED para continuar.
- **EA-CXT-02D — Panel:** Ya estás en la estación. Toca CONTROLES / DEFENSA para continuar.

### Otras ayudas y fallos

**EA-CXT-03 — Se selecciona un rack fuera del paso esperado**  
Los racks alojan servidores. Para este caso, toca el equipo marcado.

**EA-CXT-04 — Se selecciona otro equipo fuera del paso esperado**  
Sigue el marcador verde para completar el objetivo.

**EA-CXT-05 — No se puede iniciar la reconstrucción**  
La reconstrucción no pudo empezar. Abre Menú y usa «Reiniciar entrenamiento».

**EA-CXT-06 — Se selecciona la terminal antes de pulsar la acción de defensa**  
Reutiliza EA-VO-022; no hace falta grabar otro archivo.

**EA-CXT-07 — No se puede activar un control de defensa**  
El control no se pudo activar. Puedes reiniciar el entrenamiento desde Menú.

**EA-CXT-08 — El jugador silencia la alarma**  
Reutiliza EA-VO-024; solo aparece si se elige silenciar la alarma.

## Cadenas no emitidas en el flujo normal

El código conserva tres explicaciones dentro de los casos de etapa AccessReview, PaymentReview y ProtectedReview. En el recorrido actual, RunQuery entrega la interpretación específica incluida arriba y no vuelve a llamar a Enter con esas etapas. Por eso estas tres cadenas no aparecen en la ruta activa y no se duplican como tomas principales:

- **EA-ALT-01 — AccessReview, sin uso en la secuencia normal:** La cuenta abrió una sesión fuera de horario y sin segundo factor.
- **EA-ALT-02 — PaymentReview, sin uso en la secuencia normal:** La cola confirma 36 órdenes enviadas, aunque la impresora estaba apagada.
- **EA-ALT-03 — ProtectedReview, sin uso en la secuencia normal:** El evento de las 20:36 confirma el bloqueo y las 0 órdenes enviadas.

## Elementos del juego que no son líneas de Elliot

No se asignan como voz de Elliot:

- Los reportes de acciones que el jugador añade al historial, como «Inspeccioné…», «Ejecuté en la terminal…» o «Guardé la evidencia…».
- La confirmación «Estoy listo. Comencemos el entrenamiento.» aparece como intervención del jugador en el historial.
- Las notas de sistema del expediente.
- El objetivo activo, el estado/contador, las etiquetas de botones y los textos de interacción que no se entregan mediante el panel del mentor.
- Las salidas de las consultas, que son contenido del registro local, la cola de pagos o el SIEM.

## Fuentes del proyecto

- Assets/AndesSim/Scripts/TrainingDirector.cs: fases y textos base (aprox. líneas 162–310); mensajes contextuales (353–393); instrucciones y revisión de consultas (397–461); textos de evidencias (493–504); fallos, repetición y ayuda de estación (535–596).
- Assets/AndesSim/Scripts/MentorPresenter.cs: nombre presentado, asignación de mensajes al mentor, entrega de instrucciones de terminal y separación de mensajes por párrafos (líneas 21, 105–125, 148–160 y 228–247).
- Assets/AndesSim/Editor/DataCenterSceneBuilder.cs: nombres de objetivos y destinos variables (líneas 242–388).
- La escena activa y la identidad del proyecto se contrastaron mediante Unity MCP; el contenido fuente se cotejó también con una búsqueda de script a través del servidor.

## Inventario de grabaciones e integración

`Assets/VoiceTrack` contiene **52 WAV mono a 24 kHz**, con 280,04 segundos en total. Unity importó los 52 y guardó 47 referencias en la escena `DataCenter_VR`.

El clip empieza al mostrarse el texto, tras la espera de escritura de 1,2 segundos. Si el jugador activa el siguiente mensaje mientras suena una toma, la voz anterior se corta al empezar la transición. Al abrir el menú, los ajustes, el historial o la confirmación de reinicio, la voz se pausa. Al volver al diálogo, continúa desde la misma posición. Confirmar el reinicio descarta la toma pendiente.

| Archivo | Duración (s) | Uso |
| --- | ---: | --- |
| `EA-ALT-01.wav` | 3,395 | Etapa fuera del recorrido activo |
| `EA-ALT-02.wav` | 4,235 | Etapa fuera del recorrido activo |
| `EA-ALT-03.wav` | 4,303 | Etapa fuera del recorrido activo |
| `EA-CXT-01A.wav` | 3,935 | Vinculado |
| `EA-CXT-01B.wav` | 3,068 | Vinculado |
| `EA-CXT-01C.wav` | 3,567 | Vinculado |
| `EA-CXT-01D.wav` | 3,446 | Vinculado |
| `EA-CXT-01E.wav` | 3,282 | Vinculado |
| `EA-CXT-01F.wav` | 3,184 | Vinculado |
| `EA-CXT-01G.wav` | 3,171 | Vinculado |
| `EA-CXT-02A.wav` | 3,179 | Vinculado |
| `EA-CXT-02B.wav` | 3,387 | Vinculado |
| `EA-CXT-02C.wav` | 4,092 | Vinculado |
| `EA-CXT-02D.wav` | 3,388 | Vinculado |
| `EA-CXT-03.wav` | 3,617 | Vinculado |
| `EA-CXT-04.wav` | 2,771 | Vinculado |
| `EA-CXT-05.wav` | 4,096 | Vinculado |
| `EA-CXT-06.wav` | 3,399 | Misma frase que EA-VO-022 |
| `EA-CXT-07.wav` | 4,077 | Vinculado |
| `EA-CXT-08.wav` | 3,967 | Misma frase que EA-VO-024 |
| `EA-VO-001.wav` | 7,415 | Vinculado |
| `EA-VO-002.wav` | 5,102 | Vinculado |
| `EA-VO-003.wav` | 6,579 | Vinculado |
| `EA-VO-004.wav` | 7,432 | Vinculado |
| `EA-VO-005.wav` | 5,940 | Vinculado |
| `EA-VO-006.wav` | 7,705 | Vinculado |
| `EA-VO-007.wav` | 5,083 | Vinculado |
| `EA-VO-008.wav` | 5,086 | Vinculado |
| `EA-VO-009.wav` | 4,850 | Vinculado |
| `EA-VO-010.wav` | 6,887 | Vinculado |
| `EA-VO-011.wav` | 6,613 | Vinculado |
| `EA-VO-012.wav` | 4,794 | Vinculado |
| `EA-VO-013.wav` | 8,493 | Vinculado |
| `EA-VO-014.wav` | 8,430 | Vinculado |
| `EA-VO-015.wav` | 6,328 | Vinculado |
| `EA-VO-016.wav` | 8,580 | Vinculado |
| `EA-VO-017.wav` | 5,953 | Vinculado |
| `EA-VO-018.wav` | 5,390 | Vinculado |
| `EA-VO-019.wav` | 6,684 | Vinculado |
| `EA-VO-020.wav` | 6,437 | Vinculado |
| `EA-VO-021.wav` | 5,059 | Vinculado |
| `EA-VO-022.wav` | 4,376 | Vinculado |
| `EA-VO-023.wav` | 6,747 | Vinculado |
| `EA-VO-024.wav` | 6,467 | Vinculado |
| `EA-VO-025.wav` | 4,488 | Vinculado |
| `EA-VO-026.wav` | 5,659 | Vinculado |
| `EA-VO-027.wav` | 7,046 | Vinculado |
| `EA-VO-028.wav` | 11,047 | Vinculado |
| `EA-VO-029.wav` | 10,409 | Vinculado |
| `EA-VO-030.wav` | 6,800 | Vinculado |
| `EA-VO-031.wav` | 5,011 | Vinculado |
| `EA-VO-032.wav` | 5,588 | Vinculado |


