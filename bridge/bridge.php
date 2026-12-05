<?php
// one.com MCP database bridge. Deploy with bridge.config.php next to it (see bridge.config.example.php).
declare(strict_types=1);
header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');
header('X-Content-Type-Options: nosniff');

function fail(int $code, string $msg): never {
    http_response_code($code);
    echo json_encode(['error' => $msg]);
    exit;
}

$cfgFile = __DIR__ . '/bridge.config.php';
if (!is_file($cfgFile)) fail(500, 'Bridge not configured');
$cfg = require $cfgFile;

// HTTPS only.
$https = (!empty($_SERVER['HTTPS']) && $_SERVER['HTTPS'] !== 'off')
      || (($_SERVER['HTTP_X_FORWARDED_PROTO'] ?? '') === 'https');
if (!$https) fail(403, 'HTTPS required');
if (($_SERVER['REQUEST_METHOD'] ?? '') !== 'POST') fail(405, 'POST only');

// Token auth: config stores sha256 hex of the token; constant-time compare.
$token = $_SERVER['HTTP_X_BRIDGE_TOKEN'] ?? '';
if ($token === '' || !hash_equals((string)$cfg['token_sha256'], hash('sha256', $token))) {
    usleep(500000); // slow down guessing
    fail(401, 'Unauthorized');
}

$raw = file_get_contents('php://input', false, null, 0, 65537);
if ($raw === false || strlen($raw) > 65536) fail(413, 'Request too large');
$req = json_decode($raw, true);
if (!is_array($req) || !isset($req['action'])) fail(400, 'Bad request');
$args = is_array($req['args'] ?? null) ? $req['args'] : [];

$readOnly = (bool)($cfg['read_only'] ?? true);
$maxRows  = (int)($cfg['max_rows'] ?? 1000);

try {
    $pdo = new PDO(
        sprintf('mysql:host=%s;dbname=%s;charset=utf8mb4', $cfg['db_host'], $cfg['db_name']),
        $cfg['db_user'], $cfg['db_pass'],
        [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
         PDO::ATTR_EMULATE_PREPARES => false,   // native prepares; also rules out stacked statements
         PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC]
    );

    $params = array_values(is_array($args['params'] ?? null) ? $args['params'] : []);
    foreach ($params as $p) if (!is_scalar($p) && $p !== null) fail(400, 'Params must be scalars');

    switch ($req['action']) {
        case 'list_tables':
            $r = $pdo->query('SHOW TABLES')->fetchAll(PDO::FETCH_COLUMN);
            break;
        case 'describe_table':
            $t = (string)($args['table'] ?? '');
            if (!preg_match('/^[A-Za-z0-9_]{1,64}$/', $t)) fail(400, 'Invalid table name');
            $r = $pdo->query('DESCRIBE `' . $t . '`')->fetchAll();
            break;
        case 'query':
            $sql = (string)($args['sql'] ?? '');
            // Only read statements; additionally run inside a READ ONLY transaction.
            if (!preg_match('/^\s*(SELECT|SHOW|DESCRIBE|DESC|EXPLAIN)\b/i', $sql)) fail(400, 'Only SELECT/SHOW/DESCRIBE/EXPLAIN allowed');
            $pdo->exec('START TRANSACTION READ ONLY');
            $st = $pdo->prepare($sql);
            $st->execute($params);
            $rows = [];
            while (count($rows) < $maxRows && ($row = $st->fetch()) !== false) $rows[] = $row;
            $pdo->exec('ROLLBACK');
            $r = ['rows' => $rows, 'truncated' => count($rows) >= $maxRows];
            break;
        case 'execute':
            if ($readOnly) fail(403, 'Bridge is in read-only mode');
            $st = $pdo->prepare((string)($args['sql'] ?? ''));
            $st->execute($params);
            $r = ['affected_rows' => $st->rowCount(), 'last_insert_id' => $pdo->lastInsertId()];
            break;
        default:
            fail(400, 'Unknown action');
    }
    echo json_encode(['result' => $r], JSON_INVALID_UTF8_SUBSTITUTE);
} catch (Throwable $e) {
    error_log('bridge: ' . $e->getMessage());
    fail(500, 'Database error'); // details only in the server log
}
