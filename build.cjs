const fs=require('fs')
let s=fs.readFileSync('vendor/three.module.min.js','utf8')
let i=s.lastIndexOf('export{')
let engine='window.THREE=(()=>{'+s.slice(0,i)+'return {'+s.slice(i+7,s.lastIndexOf('}')).split(',').map(p=>p.split(' as ').reverse().join(':')).join(',')+'}})()'
new Function(engine)
fs.writeFileSync('Azimut.html',fs.readFileSync('game.template.html','utf8').replace('/*CONTROLS*/',()=>fs.readFileSync('controls.js','utf8')).replace('/*LANDSCAPE*/',()=>fs.readFileSync('landscape.js','utf8')).replace('/*COURSES*/',()=>fs.readFileSync('courses.js','utf8')).replace('/*TRAINING*/',()=>fs.readFileSync('training.js','utf8')).replace(' type=module','').replace('/*ENGINE*/',()=>engine+'\n/*'+fs.readFileSync('vendor/LICENSE')+'*/'))

