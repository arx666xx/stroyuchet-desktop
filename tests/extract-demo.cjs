const fs=require('fs'),vm=require('vm');
const html=fs.readFileSync('Stroyuchet-Manager.html','utf8');
const js=html.split('<script>')[1].split('// UI')[0];
fs.writeFileSync('src/demo.json',vm.runInNewContext(js+';JSON.stringify({format:KEY,projects:[sample()]},null,2)'));
