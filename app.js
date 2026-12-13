const api = '';
let chart;
const $ = id => document.getElementById(id);
async function request(url, options={}) {
  const response = await fetch(api + url, {headers:{'Content-Type':'application/json'}, ...options});
  if (!response.ok) throw new Error(await response.text() || `HTTP ${response.status}`);
  return response.status === 204 ? null : response.json();
}
function safe(value){return String(value ?? '').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));}
async function loadSummary(){
 const s=await request('/api/dashboard/summary');
 $('totalMachines').textContent=s.totalMachines;$('operational').textContent=s.operationalMachines;
 $('activeAlerts').textContent=s.activeAlerts;$('criticalAlerts').textContent=s.criticalAlerts;
}
async function loadMachines(){
 const rows=await request('/api/machines');
 $('machineRows').innerHTML=rows.map(m=>`<tr><td class="fw-semibold">${safe(m.name)}</td><td>${safe(m.machineType)}</td><td>${safe(m.location)}</td><td><span class="badge-soft ok">${safe(m.status)}</span></td></tr>`).join('') || '<tr><td colspan="4">No machines registered.</td></tr>';
 $('machineId').innerHTML=rows.map(m=>`<option value="${m.machineId}">${safe(m.name)}</option>`).join('');
}
async function loadReadings(){
 const rows=(await request('/api/readings')).reverse();
 const labels=rows.map(r=>new Date(r.recordedAt).toLocaleTimeString());
 const values=rows.map(r=>r.temperature);
 if(chart) chart.destroy();
 chart=new Chart($('readingChart'),{type:'line',data:{labels,datasets:[{label:'Temperature °C',data:values,borderColor:'#315ee8',backgroundColor:'#315ee822',fill:true,tension:.35}]},options:{responsive:true,plugins:{legend:{display:true}},scales:{y:{beginAtZero:true}}}});
}
async function loadAlerts(){
 const rows=await request('/api/alerts?activeOnly=true');
 $('alertRows').innerHTML=rows.map(a=>`<tr><td>${new Date(a.createdAt).toLocaleString()}</td><td>${safe(a.machineName)}</td><td><span class="badge-soft ${a.severity.toLowerCase()}">${safe(a.severity)}</span></td><td>${safe(a.message)}</td><td><button class="btn btn-sm btn-outline-success" onclick="resolveAlert(${a.alertId})">Resolve</button></td></tr>`).join('') || '<tr><td colspan="5" class="text-center text-muted">No active alerts. All clear.</td></tr>';
}
async function refresh(){try{await Promise.all([loadSummary(),loadMachines(),loadReadings(),loadAlerts()]);}catch(e){console.error(e);alert('Could not load dashboard. Check API and SQL Server connection. '+e.message);}}
async function resolveAlert(id){try{await request(`/api/alerts/${id}/resolve`,{method:'PUT'});await refresh();}catch(e){alert(e.message);}}
$('readingForm').addEventListener('submit',async e=>{
 e.preventDefault();
 const body={machineId:Number($('machineId').value),temperature:Number($('temperature').value),vibration:Number($('vibration').value),pressure:Number($('pressure').value)};
 try{await request('/api/readings',{method:'POST',body:JSON.stringify(body)});bootstrap.Modal.getInstance($('readingModal')).hide();await refresh();e.target.reset();}
 catch(err){alert('Unable to save reading: '+err.message);}
});
async function connectLive(){
 if(!window.signalR)return;
 const connection=new signalR.HubConnectionBuilder().withUrl('/hubs/maintenance').withAutomaticReconnect().build();
 connection.on('ReadingAdded',refresh);connection.on('AlertCreated',refresh);connection.on('AlertResolved',refresh);
 try{await connection.start();}catch(e){console.warn('Live connection unavailable; dashboard refresh still works.',e);}
}
refresh();connectLive();setInterval(()=>Promise.all([loadSummary(),loadAlerts()]).catch(console.error),15000);
