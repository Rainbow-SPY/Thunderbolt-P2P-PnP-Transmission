namespace Chiimiko.Thunderbolt.UI.UI;

internal static class MainPage
{
    internal const string Html =
        """
        <!doctype html>
        <html lang="zh-CN">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width,initial-scale=1">
        <meta http-equiv="Content-Security-Policy" content="default-src 'self' 'unsafe-inline'; img-src 'self' data:">
        <title>BoltDrop</title>
        <style>
        :root {
            color-scheme: dark;
            font-family: "Segoe UI", "Microsoft YaHei UI", sans-serif;
            background: #10141d;
            color: #edf2fa;
            font-synthesis: none;
        }
        * { box-sizing: border-box; }
        body { margin: 0; min-width: 680px; min-height: 100vh; background: #10141d; }
        button { font: inherit; cursor: pointer; border: 0; }
        .app { max-width: 1180px; margin: 0 auto; padding: 28px 34px 24px; }
        header { display: flex; align-items: center; justify-content: space-between; }
        .brand { display: flex; align-items: center; gap: 12px; }
        .mark {
            display: grid; place-items: center; width: 42px; height: 42px;
            border-radius: 13px; background: #d6a35d; color: #17202b;
            font-size: 23px; font-weight: 800;
        }
        .brand strong { display: block; font-size: 18px; letter-spacing: .2px; }
        .brand small { display: block; margin-top: 3px; color: #8391a5; font-size: 10px; letter-spacing: 2px; }
        .pill {
            padding: 8px 13px; border: 1px solid #344255; border-radius: 999px;
            color: #b8c5d6; font-size: 12px; background: #171e2a;
        }
        .hero { padding: 48px 0 34px; }
        .hero h1 { margin: 0; font-size: clamp(27px, 4vw, 39px); letter-spacing: -1px; font-weight: 650; }
        .hero p { margin: 12px 0 0; color: #94a2b5; font-size: 14px; }
        .grid { display: grid; grid-template-columns: 1fr 1.2fr; gap: 18px; }
        .panel {
            min-height: 250px; padding: 22px; border: 1px solid #293548;
            border-radius: 17px; background: #171e2a;
        }
        .panel h2 { margin: 0 0 19px; font-size: 14px; font-weight: 650; color: #dce5f1; }
        .checks { display: grid; gap: 17px; }
        .check { display: flex; align-items: center; justify-content: space-between; gap: 14px; }
        .check-name { font-size: 13px; color: #c8d2df; }
        .check-state { font-size: 11px; color: #8c9bb0; }
        .check-state.ok { color: #80d5ac; }
        .check-state.wait { color: #d7ae73; }
        .address { margin-top: 23px; padding-top: 17px; border-top: 1px solid #293548; }
        .address small { display: block; color: #8391a5; font-size: 10px; letter-spacing: 1px; }
        .address strong { display: block; margin-top: 7px; font-size: 13px; font-weight: 600; }
        .peer-list { display: grid; gap: 12px; }
        .empty { padding: 26px 0; color: #8795a8; font-size: 13px; line-height: 1.8; }
        .peer {
            padding: 15px; border: 1px solid #2d3a4e; border-radius: 12px; background: #131a25;
        }
        .peer-top { display: flex; justify-content: space-between; gap: 12px; }
        .peer-name { font-size: 14px; font-weight: 650; }
        .peer-address { margin-top: 5px; color: #8c9bb0; font-size: 11px; }
        .peer-status { color: #9caabe; font-size: 11px; white-space: nowrap; }
        .peer-checks { display: flex; flex-wrap: wrap; gap: 7px; margin-top: 13px; }
        .tag { padding: 5px 8px; border-radius: 7px; background: #202b3a; color: #9cacc0; font-size: 10px; }
        .tag.ok { color: #8edab5; background: #19352f; }
        .pairing {
            display: flex; align-items: center; justify-content: space-between;
            gap: 12px; margin-top: 13px; padding-top: 12px; border-top: 1px solid #293548;
        }
        .pair-code { color: #e8bd7c; font-size: 17px; font-weight: 750; letter-spacing: 3px; }
        button.primary {
            padding: 9px 14px; border-radius: 9px; color: #1a2029;
            background: #d6a35d; font-size: 12px; font-weight: 700;
        }
        button.primary:hover { background: #e5b976; }
        button.secondary {
            padding: 9px 14px; border: 1px solid #3b4b61; border-radius: 9px;
            color: #d3deeb; background: #202b3a; font-size: 12px;
        }
        button:disabled { opacity: .35; cursor: default; }
        footer {
            display: flex; align-items: center; justify-content: space-between;
            gap: 12px; margin-top: 20px;
        }
        .hint { color: #718096; font-size: 11px; }
        .toast {
            position: fixed; right: 24px; bottom: 24px; max-width: 430px;
            padding: 13px 17px; border: 1px solid #3a4a60; border-radius: 11px;
            background: #202b3a; color: #e7edf5; font-size: 12px; box-shadow: 0 12px 36px #0008;
        }
        .overlay {
            position: fixed; inset: 0; display: grid; place-items: center;
            background: #080c13c9; padding: 20px;
        }
        .overlay[hidden] { display: none; }
        .dialog {
            width: min(470px, 100%); padding: 24px; border: 1px solid #3a4a60;
            border-radius: 16px; background: #171e2a;
        }
        .dialog h2 { margin: 0; font-size: 18px; }
        .dialog p { color: #9aa9bc; font-size: 12px; line-height: 1.7; }
        .dialog-files { max-height: 180px; overflow: auto; margin: 15px 0; color: #cbd6e4; font-size: 12px; }
        .dialog-actions { display: flex; justify-content: flex-end; gap: 9px; }
        .progress { margin-top: 17px; }
        .progress-track { height: 6px; border-radius: 9px; background: #293548; overflow: hidden; }
        .progress-fill { width: 0; height: 100%; background: #80d5ac; transition: width .15s linear; }
        .progress-text { display: flex; justify-content: space-between; margin-top: 8px; color: #91a0b4; font-size: 10px; }
        @media (max-width: 850px) {
            .app { padding: 20px; }
            .grid { grid-template-columns: 1fr; }
            .hero { padding: 35px 0 25px; }
        }
        </style>
        </head>
        <body>
        <div class="app">
            <header>
                <div class="brand">
                    <div class="mark">B</div>
                    <div><strong>BoltDrop</strong><small>THUNDERBOLT PNP</small></div>
                </div>
                <div id="state" class="pill">正在初始化</div>
            </header>

            <section class="hero">
                <h1>插上雷电线，剩下的交给软件。</h1>
                <p>自动检测 USB4 主机、P2P 网络与可信设备。</p>
            </section>

            <section class="grid">
                <div class="panel">
                    <h2>本机检测</h2>
                    <div id="checks" class="checks"></div>
                    <div class="address">
                        <small>USB4 NETWORK ADDRESS</small>
                        <strong id="localAddress">等待检测</strong>
                    </div>
                </div>

                <div class="panel">
                    <h2>对端设备</h2>
                    <div id="peers" class="peer-list">
                        <div class="empty">正在等待设备发现。</div>
                    </div>
                </div>
            </section>

            <footer>
                <button id="refresh" class="secondary" data-action="inspect">重新检测</button>
                <span id="hint" class="hint">两台电脑都需要运行 BoltDrop。</span>
            </footer>
        </div>

        <div id="toast" class="toast" hidden></div>

        <div id="incoming" class="overlay" hidden>
            <div class="dialog">
                <h2 id="incomingTitle">接收文件</h2>
                <p id="incomingSummary"></p>
                <div id="incomingFiles" class="dialog-files"></div>
                <div class="dialog-actions">
                    <button class="secondary" data-action="decision" data-accepted="false">拒绝</button>
                    <button class="primary" data-action="decision" data-accepted="true">接收</button>
                </div>
            </div>
        </div>

        <div id="progress" class="panel" style="position:fixed;left:24px;bottom:24px;width:min(430px,calc(100vw - 48px));min-height:0;padding:15px 17px" hidden>
            <div id="progressName" class="check-name">文件传输</div>
            <div class="progress">
                <div class="progress-track"><div id="progressFill" class="progress-fill"></div></div>
                <div class="progress-text"><span id="progressBytes">0 B</span><span id="progressPercent">0%</span></div>
            </div>
        </div>

        <script>
        const post = (action, payload = {}) =>
            window.chrome.webview.postMessage({ action, ...payload });

        const escapeHtml = value =>
            String(value ?? '').replace(/[&<>"']/g, character => ({
                '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
            })[character]);

        const formatBytes = value => {
            if (!Number.isFinite(value) || value <= 0) return '0 B';
            const units = ['B', 'KB', 'MB', 'GB', 'TB'];
            const index = Math.min(Math.floor(Math.log(value) / Math.log(1024)), units.length - 1);
            return `${(value / Math.pow(1024, index)).toFixed(index === 0 ? 0 : 2)} ${units[index]}`;
        };

        let activeTransferId = null;

        function showToast(message) {
            const toast = document.getElementById('toast');
            toast.textContent = message;
            toast.hidden = false;
            clearTimeout(showToast.timer);
            showToast.timer = setTimeout(() => toast.hidden = true, 4200);
        }

        function renderSnapshot(snapshot) {
            const local = snapshot.local;
            const checks = [
                ['USB4 Host Router', local.hasUsb4HostRouter, '主机路由器'],
                ['USB4 P2P Adapter', local.hasUsb4P2PAdapter, '主机间虚拟网卡'],
                ['USB4 Network', local.hasUsb4NetworkInterface, '169.254/16 链路本地接口']
            ];

            document.getElementById('checks').innerHTML = checks.map(([name, ready, detail]) => `
                <div class="check">
                    <span class="check-name">${name}<span class="check-state"> · ${detail}</span></span>
                    <span class="check-state ${ready ? 'ok' : 'wait'}">${ready ? '已检测' : '等待'}</span>
                </div>
            `).join('');

            const network = local.networkAdapters?.find(adapter => adapter.isOperational);
            document.getElementById('localAddress').textContent = network?.ipv4Address || '等待 USB4 连接';

            const state = document.getElementById('state');
            state.textContent = snapshot.canTransfer
                ? '可传输'
                : local.isReady
                    ? '等待配对'
                    : local.hasUsb4HostRouter
                        ? '等待连接'
                        : '硬件未就绪';

            const peers = snapshot.peers || [];
            document.getElementById('peers').innerHTML = peers.length
                ? peers.map(peer => {
                    const status = peer.isReady
                        ? (peer.isTrusted ? '已配对' : '待配对')
                        : '能力未满足';

                    const action = !peer.isReady
                        ? '<button class="secondary" disabled>未就绪</button>'
                        : peer.isTrusted
                            ? `<button class="primary" data-action="send" data-id="${peer.machineId}">发送文件</button>`
                            : `<button class="primary" data-action="pair" data-id="${peer.machineId}">确认配对</button>`;

                    return `
                        <div class="peer">
                            <div class="peer-top">
                                <div>
                                    <div class="peer-name">${escapeHtml(peer.machineName)}</div>
                                    <div class="peer-address">${escapeHtml(peer.ipv4Address)}</div>
                                </div>
                                <span class="peer-status">${status}</span>
                            </div>
                            <div class="peer-checks">
                                <span class="tag ${peer.hasUsb4HostRouter ? 'ok' : ''}">Host Router</span>
                                <span class="tag ${peer.hasUsb4P2PAdapter ? 'ok' : ''}">P2P Adapter</span>
                                <span class="tag ${peer.hasUsb4NetworkInterface ? 'ok' : ''}">Network</span>
                            </div>
                            <div class="pairing">
                                <div>
                                    ${peer.isTrusted
                                        ? '<span class="check-state ok">可信设备</span>'
                                        : `<div class="check-state">配对验证码</div><div class="pair-code">${escapeHtml(peer.pairingCode)}</div>`}
                                </div>
                                ${action}
                            </div>
                        </div>
                    `;
                }).join('')
                : '<div class="empty">未发现对端设备。<br>连接 USB4 线缆，并确认另一台电脑也已启动 BoltDrop。</div>';

            document.getElementById('hint').textContent = peers.some(peer => peer.isReady && !peer.isTrusted)
                ? '两台设备对照验证码一致后，分别确认配对。'
                : '文件仅通过 USB4 P2P 网络接口传输。';
        }

        function showIncomingOffer(offer) {
            activeTransferId = offer.transferId;
            document.getElementById('incomingTitle').textContent = `${offer.senderName} 请求发送文件`;
            document.getElementById('incomingSummary').textContent =
                `${offer.files.length} 个文件 · ${formatBytes(offer.totalBytes)}`;
            document.getElementById('incomingFiles').innerHTML = offer.files
                .map(file => `<div>${escapeHtml(file.name)} · ${formatBytes(file.length)}</div>`)
                .join('');
            document.getElementById('incoming').hidden = false;
        }

        function renderProgress(progress) {
            const panel = document.getElementById('progress');
            panel.hidden = false;
            document.getElementById('progressName').textContent =
                `${progress.isSending ? '正在发送' : '正在接收'} · ${progress.fileName}`;

            const percent = progress.totalBytes > 0
                ? Math.min(100, progress.transferredBytes / progress.totalBytes * 100)
                : 100;

            document.getElementById('progressFill').style.width = `${percent}%`;
            document.getElementById('progressBytes').textContent =
                `${formatBytes(progress.transferredBytes)} / ${formatBytes(progress.totalBytes)}`;
            document.getElementById('progressPercent').textContent = `${percent.toFixed(1)}%`;
        }

        document.addEventListener('click', event => {
            const button = event.target.closest('[data-action]');
            if (!button || button.disabled) return;

            const action = button.dataset.action;

            if (action === 'inspect')
                post('inspect');

            if (action === 'pair') {
                const code = button.closest('.peer')?.querySelector('.pair-code')?.textContent;
                if (!window.confirm(`请确认对端显示的验证码也是 ${code}。`)) return;
                post('pair', { machineId: button.dataset.id });
            }

            if (action === 'send')
                post('send', { machineId: button.dataset.id });

            if (action === 'decision') {
                document.getElementById('incoming').hidden = true;
                post('decision', {
                    transferId: activeTransferId,
                    accepted: button.dataset.accepted === 'true'
                });
            }
        });

        window.chrome.webview.addEventListener('message', event => {
            const message = event.data;

            if (message.type === 'busy') {
                document.getElementById('state').textContent = '检测中';
                return;
            }

            if (message.type === 'snapshot') {
                renderSnapshot(message.snapshot);
                return;
            }

            if (message.type === 'incomingOffer') {
                showIncomingOffer(message.offer);
                return;
            }

            if (message.type === 'progress') {
                renderProgress(message.progress);
                return;
            }

            if (message.type === 'transferCompleted') {
                document.getElementById('progress').hidden = true;
                showToast(message.completed.isSending
                    ? '文件发送完成。'
                    : `文件接收完成：${message.completed.savedPaths.length} 个文件已保存。`);
                return;
            }

            if (message.type === 'transferResult') {
                document.getElementById('progress').hidden = true;
                showToast(`发送完成：${message.result.fileCount} 个文件 · ${formatBytes(message.result.totalBytes)}`);
                return;
            }

            if (message.type === 'error') {
                document.getElementById('progress').hidden = true;
                showToast(message.message);
            }
        });
        </script>
        </body>
        </html>
        """;
}