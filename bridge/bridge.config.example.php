<?php
// Copy to bridge.config.php on the server and fill in. NEVER commit the real file.
// Generate a token:   php -r 'echo bin2hex(random_bytes(32)), PHP_EOL;'
// Store its hash:     php -r 'echo hash("sha256", "YOUR_TOKEN"), PHP_EOL;'
return [
    'token_sha256' => 'sha256-hex-of-your-token',
    'db_host' => 'localhost',          // see one.com control panel -> MySQL
    'db_name' => 'your_db',
    'db_user' => 'your_user',
    'db_pass' => 'your_password',
    'read_only' => true,               // set false to allow the "execute" action
    'max_rows' => 1000,
];
