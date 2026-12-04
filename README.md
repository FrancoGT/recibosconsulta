# Consulta de recibos de pago

Servicio REST de solo lectura que busca recibos por la combinación de código TUPA y número de recibo. Se reutiliza el proyecto existente ASP.NET Core 10 y su configuración; no existían base de datos ni autenticación configuradas. El importe usa `decimal`, equivalente apropiado en C# al requisito de `BigDecimal` en Java. No se agregan credenciales ni datos reales.

## Requisitos e instalación

- SDK .NET 10 (el proyecto apunta a `net10.0`).
- Acceso a NuGet para restaurar las dependencias existentes del proyecto.

Desde la raíz del repositorio:

```bash
dotnet restore recibosconsulta.slnx
dotnet build recibosconsulta.slnx --no-restore
dotnet run --project recibosconsulta --no-launch-profile -- --environment Local --urls http://localhost:8083
```

El entorno `Local` registra un repositorio en memoria, inmutable, con 12 recibos ficticios, tres por cada TUPA. No necesita motor de base de datos, variables de conexión ni migraciones. La configuración complementaria está en `appsettings.Local.json`. También puede seleccionarse con `ASPNETCORE_ENVIRONMENT=Local`; `--no-launch-profile` evita que los perfiles de Visual Studio sobrescriban el entorno o el puerto. Fuera de Local se conserva la redirección HTTPS existente. No hay autenticación configurada para esta ruta.

## Contrato HTTP

`POST /api_siat_prueba/ConsultasWeb/reciboXConcepto`

| Parámetro | Ubicación | Tipo | Obligatorio | Ejemplo |
| --- | --- | --- | --- | --- |
| `id_tupa` | URL / query | Entero positivo de 32 bits (1–2147483647) | Sí | `2372` |
| `numero_recibo` | URL / query | Cadena no vacía de dígitos ASCII `0`–`9` | Sí | `9000001` o `0000123` |

La ruta se publica con la grafía indicada. En ASP.NET Core el enrutamiento también acepta diferencias de mayúsculas. No se requiere cuerpo ni `Content-Type` en la solicitud. Se conserva el número de recibo como texto, sin recortarlo ni convertirlo a entero. Los parámetros repetidos se rechazan. La operación no escribe datos, aunque utiliza POST.

```bash
curl -X POST "http://localhost:8083/api_siat_prueba/ConsultasWeb/reciboXConcepto?id_tupa=2372&numero_recibo=9000001" -H "Accept: application/json"
```

En Windows PowerShell puede utilizarse `curl.exe` para evitar el alias de versiones antiguas.

### Postman

1. Seleccionar **POST** e ingresar `http://localhost:8083/api_siat_prueba/ConsultasWeb/reciboXConcepto`.
2. En **Params**, agregar `id_tupa` = `2372` y `numero_recibo` = `9000001`; comprobar que ambos estén habilitados.
3. En **Headers**, agregar `Accept: application/json`.
4. Seleccionar **Body → none** y enviar.

## Respuestas

Todas las respuestas de consulta siguientes tienen `Content-Type: application/json`. `status` siempre es texto, `dato` siempre es un arreglo y `codigo` es numérico. Las decisiones de ausencia, validación y error que siguen se implementaron al no existir un contrato previo.

### Coincidencia: HTTP 200

```json
{
  "status": "true",
  "mensaje": "Se procedio correctamente la consulta",
  "dato": [
    {
      "numero_recibo": "9000001",
      "fecha_hora": "2026-11-17",
      "observaciones": "",
      "importe_total": 38.4,
      "estado_iid": 1,
      "estado": "ACTIVO",
      "nombre": "PERSONA DE PRUEBA",
      "descripcion": "PAGO POR DERECHOS DE TRAMITE"
    }
  ],
  "codigo": 1
}
```

`fecha_hora` usa `DateOnly` y se serializa como `YYYY-MM-DD`; `importe_total` es un número JSON respaldado por `decimal`. Para verificar los ceros iniciales, consultar `id_tupa=2372&numero_recibo=0000123`: devuelve ese mismo texto, importe `12.50`, nombre `PERSONA FICTICIA` y descripción `CONCEPTO DE PRUEBA`.

### Sin coincidencias: HTTP 200

Ejemplo: `id_tupa=3243&numero_recibo=9000001`. Un recibo de otro TUPA no coincide. Tampoco `123` coincide con `0000123`.

```json
{"status":"true","mensaje":"No se encontraron recibos","dato":[],"codigo":1}
```

### Parámetros faltantes o inválidos: HTTP 400

Si falta `id_tupa`, es cero, negativo, no numérico o excede el rango:

```json
{"status":"false","mensaje":"El parámetro id_tupa es obligatorio y debe ser un entero positivo","dato":[],"codigo":0}
```

Si falta `numero_recibo`, está vacío o contiene caracteres distintos de dígitos (por ejemplo `12a`):

```json
{"status":"false","mensaje":"El parámetro numero_recibo es obligatorio y debe contener solo dígitos","dato":[],"codigo":0}
```

### Fallo inesperado o de datos: HTTP 500

```json
{"status":"false","mensaje":"Ocurrió un error al consultar los recibos","dato":[],"codigo":0}
```

Internamente se registra el tipo técnico de excepción y el identificador de traza. Se omiten mensajes del proveedor, parámetros, credenciales y datos personales. Fuera del entorno Local, una consulta válida produce este error porque todavía no existe conexión institucional; no se sirven datos ficticios en producción.

El registro usa consola y conserva los niveles configurados; no requiere permisos del registro de eventos de Windows.

## Pruebas de integración

```bash
dotnet run --project recibosconsulta.IntegrationTests
```

Verificación realizada en este entorno: `dotnet run --project recibosconsulta.IntegrationTests -c Integration --no-restore`, con **14 pruebas aprobadas**. La restauración se realizó desde la caché local de NuGet debido a restricciones de red. El aviso de puerto HTTPS durante la prueba de producción es esperado: esa prueba usa HTTP de loopback sin configurar un puerto HTTPS.

Es un ejecutor de integración autocontenido, sin paquetes de pruebas adicionales. Devuelve código de salida distinto de cero si falla una aserción. Compila el servicio, inicia Kestrel en el mismo proceso con puertos libres de loopback y envía POST reales con cuerpo vacío. Verifica éxito, nombres y tipos JSON, fecha e importe, ceros iniciales, TUPA distinto, número inexistente, validación de ambos parámetros, parámetros repetidos y el HTTP 500 fuera de Local. Detiene los servidores al terminar. Se ejecuta con `dotnet run`, no con `dotnet test`.

Si el entorno restringe la escritura en el directorio personal de .NET, puede configurar en PowerShell antes de los comandos:

```powershell
$env:DOTNET_CLI_HOME = Join-Path $PWD '.dotnet-cli'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
```

## Contenedores y Visual Studio

El Dockerfile y `DockerDefaultTargetOS` usan Linux para ser compatibles con WSL Containers (`wslc`) y motores Docker Linux. Una imagen `nanoserver-ltsc2022` es de Windows; intentar usarla con `wslc` produce `operating system is not supported` y puede aparecer como `E_FAIL` al preparar el contenedor en Visual Studio.

Después de actualizar los archivos, detener la depuración, recargar el proyecto y volver a ejecutar el perfil **Container (Dockerfile)**. No hace falta reinstalar WSL por este mensaje. Las fases de compilación usan `$BUILD_CONFIGURATION`, la sintaxis del shell Linux.

Desde la raíz, para compilar la imagen completa con WSL Containers:

```powershell
wslc build -f recibosconsulta/Dockerfile -t recibosconsulta:local .
```

### Ejecutar con Docker sin depender de Visual Studio

Con Docker Desktop iniciado y en modo Linux, abrir PowerShell en la raíz del repositorio:

```powershell
cd C:\Users\LENOVO\source\repos\recibosconsulta
docker build -f recibosconsulta/Dockerfile --target final -t recibosconsulta:local .
```

Si la compilación termina correctamente, iniciar el servicio:

```powershell
docker run --rm --name recibosconsulta-prueba -p 8082:8080 -e ASPNETCORE_ENVIRONMENT=Local -e ASPNETCORE_HTTP_PORTS=8080 recibosconsulta:local
```

Mantener la consola abierta y esperar `Now listening on: http://[::]:8080` o un mensaje equivalente. `8080` es el puerto interno; el puerto que se usa desde Windows y Postman es **8082**. Este mapeo permite conservar el contenedor de Visual Studio que ocupa el puerto 8080. La fase `final` incluye la aplicación publicada y su punto de entrada; no usar `--target base` para esta ejecución independiente.

En Postman seleccionar **POST**, ingresar la siguiente URL y elegir **Body → none**:

```text
http://localhost:8082/api_siat_prueba/ConsultasWeb/reciboXConcepto?id_tupa=2372&numero_recibo=9000001
```

También pueden ingresarse `id_tupa=2` y `numero_recibo=9000001` desde **Params**. Agregar `Accept: application/json`. Para comprobar la misma petición desde otra ventana de PowerShell:

```powershell
curl.exe --noproxy "*" -v --max-time 15 -X POST "http://127.0.0.1:8082/api_siat_prueba/ConsultasWeb/reciboXConcepto?id_tupa=2372&numero_recibo=9000001" -H "Accept: application/json"
```

Se espera HTTP `200` y el recibo ficticio del ejemplo. Para revisar o detener únicamente este contenedor:

```powershell
docker ps -a --filter "name=^/recibosconsulta-prueba$" --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}\t{{.Image}}"
docker logs --tail 100 recibosconsulta-prueba
docker top recibosconsulta-prueba
docker stop recibosconsulta-prueba
```

También puede detenerse con **Ctrl+C** en la consola donde se ejecutó `docker run`. Por usar `--rm`, el contenedor se elimina al detenerse; la imagen permanece. Para volver a ejecutarlo, repetir `docker run`. Si se modifica el código, detenerlo, repetir `docker build` y volver a ejecutar `docker run`.

### Ejecutar desde Visual Studio

El perfil **Container (Dockerfile)** de Visual Studio publica HTTP en el puerto fijo `8080` y selecciona el entorno `Local` con datos ficticios. Después de modificar el perfil, detener y volver a iniciar la depuración para recrear el contenedor con el nuevo mapeo. Esta configuración HTTP es para pruebas locales.

Establecer `recibosconsulta` como proyecto de inicio, seleccionar **Container (Dockerfile)** junto al botón de ejecución y pulsar **F5** o **Ctrl+F5**. La preparación de imágenes por sí sola no garantiza que el servicio esté ejecutándose. Consultar **Ver → Salida → Herramientas de contenedor** y **Compilación** si no arranca.

### Diagnóstico del contenedor de Visual Studio

Estos comandos se limitan a este proyecto y no afectan a contenedores de otros proyectos:

```powershell
docker ps -a --filter "label=com.microsoft.visual-studio.project-name=recibosconsulta" --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}\t{{.Image}}"
docker top recibosconsulta
docker logs --tail 100 recibosconsulta
```

Los últimos dos comandos suponen que el nombre mostrado por el primero es `recibosconsulta`; si cambia, sustituirlo por el nombre mostrado.

Si `docker top` muestra únicamente lo siguiente, el contenedor está esperando a Visual Studio y la aplicación todavía no está en ejecución:

```text
dotnet --roll-forward Major /VSTools/DistrolessHelper/DistrolessHelper.dll --wait
```

En ese estado, `docker ps` puede mostrar `Up` y un puerto publicado, y `docker logs` puede estar vacío. Eso no confirma que Kestrel esté escuchando. Iniciar la aplicación con F5/Ctrl+F5 y revisar la salida de Visual Studio; como alternativa, seguir la ejecución independiente en **8082** descrita arriba.

| Síntoma | Qué comprobar |
| --- | --- |
| `ECONNREFUSED 127.0.0.1:32770` | El puerto usado no acepta conexiones. Revisar el puerto publicado actual y si el servicio está iniciado; no reutilizar puertos aleatorios de sesiones anteriores. |
| `socket hang up` o `curl: (56)` | La conexión se corta. Revisar procesos y logs; en el caso observado solo se ejecutaba `DistrolessHelper --wait`. |
| Contenedor `Up`, sin logs de la aplicación | Verificar con `docker top` que se ejecute el servicio, además del proceso auxiliar. |
| Puerto ocupado al hacer `docker run` | Usar un puerto libre del host. Si se cambia `8082:8080`, actualizar también el puerto en Postman. |

Para trabajar sin Docker, ejecutar `dotnet run --project recibosconsulta --launch-profile Local` y esperar `Now listening on: http://localhost:8083`. Mantener la consola abierta. El puerto local 8083 debe estar libre; puede mantenerse el contenedor de Visual Studio en 8080. Usar siempre **POST**, **HTTP** y **Body → none** para los ejemplos locales; abrir una URL en el navegador envía GET.

## Conexión institucional

Se separaron controlador (`Controllers/RecibosController.cs`), lógica (`Services/ReciboService.cs`) y acceso a datos (`Data/IReciboRepository.cs`). El adaptador local filtra una colección por ambos argumentos; no ejecuta SQL ni construye consultas concatenando entradas.

Para implementar el adaptador real faltan: motor y versión de la base de datos, servidor/puerto y nombre de base, esquema/tablas o vista/procedimiento autorizado, columnas y relaciones TUPA–recibo, tipos y reglas de estados/fechas/nulos, tratamiento de duplicados, mecanismo de autenticación, permisos de solo lectura y requisitos de red/TLS. El número debe almacenarse/consultarse como texto para conservar sus ceros.

El adaptador real deberá implementar `IReciboRepository`, filtrar por **ambos** parámetros con comandos parametrizados del proveedor y sustituir `UnconfiguredReciboRepository` en la inyección de dependencias. No hay variables de conexión activas ni se incluye un proveedor SQL sin conocer el motor. Una futura configuración podría usar `ConnectionStrings__Institucional` mediante variables de entorno o un gestor de secretos, con un valor ficticio como `Server=servidor-ejemplo;Database=base-ejemplo;...`; esa clave todavía no es consumida por el servicio. No colocar credenciales en archivos versionados.

