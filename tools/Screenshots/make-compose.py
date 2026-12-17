"""Erzeugt aus docker-compose.yml einen getrennten Demo-Stack (eigene Container, Ports und Volumes) für Screenshots."""
import pathlib, yaml

root = pathlib.Path(__file__).resolve().parents[2]
c = yaml.safe_load((root / 'docker-compose.yml').read_text())
c['name'] = 'werkbank_screens'
services = c['services']
for name in ['sftp-test', 'minio-test', 'minio-test-init', 'webdav-test', 'docker-control']:
    services.pop(name)
volumes = {'./data': 'appdata', './data/keys': 'keys', './data/recepta': 'recepta', './data/locatio': 'locatio', './data/postgres': 'pg'}
for name, s in services.items():
    s['container_name'] = s['container_name'].replace('_dev', '_screens')
    if 'build' in s:
        s['build']['context'] = str(root)
    s.pop('ports', None)
    s['networks'] = ['kuestencode_network_dev']
    s['restart'] = 'no'
    mounts = [volumes[src] + ':' + dst for src, dst in (v.split(':', 1) for v in s.get('volumes', []))
              if src in volumes and dst != '/app/backup-source']
    if name == 'host':
        mounts.append('keys:/app/data/keys')
    s['volumes'] = mounts
    if isinstance(s.get('environment'), list):
        s['environment'] = [e.replace('kuestencode_{0}_dev', 'kuestencode_{0}_screens') for e in s['environment']]
services['postgres']['ports'] = ['127.0.0.1:15432:5432']
services['host']['ports'] = ['127.0.0.1:18080:8080']
c['networks'] = {'kuestencode_network_dev': {'driver': 'bridge'}}
c['volumes'] = {v: {} for v in set(volumes.values())}
out = pathlib.Path(__file__).parent / 'docker-compose.screens.yml'
out.write_text(yaml.safe_dump(c, sort_keys=False))
print(out)
