# Prueba técnica Genera · Importador de marcaciones

## Qué hace el proyecto
Solución a una prueba técnica de Desarrollador .NET Semi Senior para Genera (Control de Asistencia). Todos los datos son ficticios. Se evalúa: resultado correcto, validaciones completas, idempotencia, pruebas, decisiones explicadas y código que corre a la primera. No suman puntos las soluciones extensas ni los frameworks innecesarios.

- Parte 1 (sql/): corrige dbo.sp_calcula_horas_dia, que entrega por trabajador y día la entrada, la salida, las horas trabajadas, los minutos de atraso y el estado (Completo, Sin salida, Ausente), incluidos los turnos que cruzan medianoche. Agrega los índices necesarios sobre dbo.Marcacion.
- Parte 2 (src/): aplicación de consola que importa un CSV de marcaciones a dbo.Marcacion para la empresa 1. Valida cada fila, deja las rechazadas en rechazos.csv con su motivo y muestra un resumen en consola.
- Parte 3: nota de uso de IA en el README (máximo 10 líneas).

## Stack
- .NET 8, C#, aplicación de consola. SDK fijado en global.json.
- SQL Server 2016 o superior. LocalDB por defecto.
- Dapper + Microsoft.Data.SqlClient para el acceso a datos.
- Microsoft.Extensions.Configuration (JSON + variables de entorno).
- xUnit para las pruebas.

## Estructura
- src/Genera.Marcaciones/Dominio: tipos y lógica pura (RUT, marcación, rechazo). Sin acceso a archivos ni a base de datos.
- src/Genera.Marcaciones/Importacion: lectura del CSV, validación de filas y orquestación de la carga.
- src/Genera.Marcaciones/Datos: único punto de acceso a SQL Server.
- tests/Genera.Marcaciones.Tests: pruebas de la lógica pura, sin base de datos.
- sql/: scripts entregables de la Parte 1.
- kit/: archivos originales del enunciado. No se modifican.
- data/marcaciones.csv: archivo de entrada de ejemplo.

## Comandos
- Compilar: dotnet build
- Pruebas: dotnet test
- Ejecutar: dotnet run --project src/Genera.Marcaciones -- data/marcaciones.csv

## Configuración
- appsettings.json: ConnectionStrings:PruebaGenera, Importacion:EmpresaId, Importacion:RutaArchivo, Importacion:RutaRechazos.
- La variable de entorno ConnectionStrings__PruebaGenera sobrescribe la cadena de conexión.
- La ruta del CSV llega como primer argumento; si no viene, se usa Importacion:RutaArchivo.

## Base de datos (tablas relevantes)
- Trabajador(TrabajadorId, EmpresaId, Rut VARCHAR(12), Nombre, Activo). Rut en formato canónico: sin puntos, con guion, DV en mayúscula (12345678-5).
- Marcacion(MarcacionId IDENTITY, TrabajadorId, FechaHora DATETIME2(0), Tipo CHAR(1) 'E' o 'S', Origen VARCHAR(20)).
- Turno(TurnoId, Nombre, HoraEntrada, HoraSalida, CruzaMedianoche) y TrabajadorTurno(TrabajadorId, Fecha, TurnoId).
- No se cambian las columnas de Marcacion. Se pueden agregar índices o restricciones, explicándolos en el README.

## Reglas del enunciado (no negociables)
- SQL siempre parametrizado. Nunca concatenar valores en una consulta.
- Las filas válidas se insertan en UNA sola transacción; las rechazadas no detienen la carga.
- Idempotencia: volver a ejecutar el programa con el mismo archivo no inserta nada.
- Procedimiento: no cambiar nombres ni tipos de las columnas de salida. Debe listar a todos los trabajadores activos de la empresa con turno ese día, incluidos los ausentes.
- Nunca incluir contraseñas, servidores que no sean locales ni datos reales en el repositorio.

## Reglas de dominio

### Formato del CSV
- Separador ;, con encabezado: rut;fecha_hora;tipo;origen.
- Fecha exacta yyyy-MM-dd HH:mm:ss con InvariantCulture.
- Ignorar líneas vacías, pero contarlas para el número de línea (el encabezado es la línea 1).
- Quitar el BOM UTF-8 y hacer trim al encabezado y a cada campo.
- origen se guarda tal cual y no participa en la detección de duplicados.

### Errores de archivo
Detienen todo, terminan con código de salida distinto de 0 y no se inserta nada: falta la ruta, el archivo no existe o no se puede leer, el archivo está vacío o el encabezado es inválido. Un archivo con solo encabezado es válido (0 leídas).

### Errores de fila
La fila se rechaza con el primer motivo que falle, en este orden, y la carga sigue:
1. Cantidad de columnas distinta de 4 o campos obligatorios vacíos.
2. RUT inválido (dígito verificador módulo 11). Normalizar: sin puntos, con guion, DV en mayúscula, sin ceros a la izquierda (9.876.543-3 queda 9876543-3).
3. fecha_hora no parseable, tipo distinto de E o S, u origen de más de 20 caracteres (Origen es VARCHAR(20) y haría fallar la transacción completa).
4. Trabajador inexistente, inactivo o de otra empresa.
5. Duplicado (mismo trabajador, fecha_hora y tipo) dentro del archivo o contra la base de datos.

### Salidas
- rechazos.csv: separador ;, encabezado linea;rut;motivo.
- Resumen en consola: leídas (filas de datos, sin encabezado ni líneas vacías), aceptadas y rechazadas.
- Resultado esperado con data/marcaciones.csv sobre el kit 01 recién cargado (a confirmar): 18 leídas, 9 aceptadas, 9 rechazadas. En la segunda ejecución, 0 aceptadas.

## Decisiones tomadas
No proponer alternativas a estas decisiones salvo que el usuario lo pida.
- Dapper en vez de EF Core: una sola carga, SQL visible y sin migraciones sobre una tabla existente.
- string.Split(';') en vez de CsvHelper: el formato no tiene comillas ni separadores dentro de los campos.
- Índice único (TrabajadorId, FechaHora, Tipo) en Marcacion: asegura la idempotencia y sirve al procedimiento de la Parte 1.
- Sin Clean Architecture, CQRS, MediatR ni repositorio genérico.

## Paquetes permitidos
- src: Dapper, Microsoft.Data.SqlClient, Microsoft.Extensions.Configuration.Json, Microsoft.Extensions.Configuration.EnvironmentVariables.
- tests: los del template de xUnit.
- Cualquier otro paquete: preguntar antes de agregarlo.

## Restricciones

### Código
- El código debe entenderse por sí solo: nombres claros, métodos cortos, una responsabilidad por clase.
- Comentarios solo cuando sean estrictamente necesarios para entender una regla no evidente (por ejemplo, el cálculo del dígito verificador o la ventana del turno nocturno). Nunca comentar lo que el código ya dice.
- Nombres de variables, métodos, clases y parámetros en español, claros respecto de lo que hacen. En los identificadores, sin tildes ni ñ. Las palabras reservadas y las APIs del framework quedan en inglés.
- Variables con tipo explícito (string, int, List<Rechazo>, (string Cuerpo, char Digito), etc.), también en deconstrucciones, out y patrones. No usar var, salvo donde el lenguaje lo exige (tipos anónimos).
- Priorizar LINQ cuando sea posible y el resultado siga siendo legible. Materializar (ToList, ToHashSet) cuando una secuencia se recorre más de una vez.

### Git
- No ejecutar git commit ni git push. Al terminar una tarea, proponer un mensaje de commit y esperar a que el usuario lo haga.

### Variables de entorno y secretos
- Se puede conocer el nombre y la estructura de las variables de entorno (por ejemplo, en appsettings.json o en el código que las lee), pero nunca leer ni mostrar sus valores.
- No ejecutar printenv, env, set, echo de una variable, Get-ChildItem Env: ni equivalentes, y no abrir archivos .env.
- Si se necesita saber si una variable existe o tiene valor, preguntarle al usuario.

## Forma de trabajo
- Una tarea a la vez. No adelantar trabajo de tareas siguientes.
- Antes de un cambio que toque varios archivos o implique una decisión de diseño, presentar un plan corto y esperar aprobación.
- Ante una ambigüedad, preguntar en vez de asumir.
- No modificar los archivos de kit/.

## Pruebas
- xUnit, sin base de datos ni archivos reales: se prueba la lógica pura.
- Nombre: Metodo_Escenario_ResultadoEsperado (por ejemplo, Validar_RutConDvIncorrecto_RetornaInvalido).
- Estructura Arrange-Act-Assert. Usar Theory con InlineData para casos del mismo tipo.

## Definición de terminado
Una tarea está terminada cuando:
- dotnet build compila sin errores ni advertencias nuevas.
- dotnet test pasa completo.
- Se entrega un resumen corto de qué cambió y por qué.
- Se propone un mensaje de commit en Conventional Commits y en español (feat:, fix:, test:, refactor:, chore:, docs:).
