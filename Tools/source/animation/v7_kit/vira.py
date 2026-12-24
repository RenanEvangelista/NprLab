"""Which clips should have the axe turned half a turn, so that the joints of the game do not roll it."""
import os,sys,json,itertools,numpy as np; D=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,D)
from solve import *
L=np.load(D+'/locais.npz'); a=I['arma_r']; P=PAR[a]; chain=[]; 
RL=lambda i:np.linalg.inv(np.linalg.inv(M0[PAR[i]])@M0[i])
AXR=np.array(json.load(open(D+'/rest.json'))['axe']); t=np.linalg.inv(M0[a])@AXR@np.diag([-1.,-1,1,1])@np.linalg.inv(AXR)@M0[a]
ang=lambda A,B:np.degrees(np.arccos(np.clip((np.trace(A[:3,:3].T@B[:3,:3])-1)/2,-1,1)))
E=[('GUARDA',0,'COMBO_LEVE',0,3),('COMBO_LEVE',117,'GUARDA',0,3),('GUARDA',0,'PESADO',0,2),('PESADO',51,'GUARDA',0,2),('COMBO_LEVE',20,'PESADO',0,1),('COMBO_LEVE',37,'PESADO',0,1),('COMBO_LEVE',63,'PESADO',0,1),('PESADO',11,'CARGA',0,2),('CARGA',36,'PESADO',11,2),
('GUARDA',0,'LANCADOR',0,2),('COMBO_LEVE',10,'LANCADOR',0,1),('COMBO_LEVE',20,'LANCADOR',0,1),('COMBO_LEVE',37,'LANCADOR',0,1),('LANCADOR',17,'AEREO_1',0,3),('AEREO_1',15,'AEREO_2',0,3),('AEREO_2',17,'MERGULHO',0,3),('LANCADOR',17,'MERGULHO',0,2),('AEREO_1',15,'MERGULHO',0,1),
('MERGULHO',39,'GUARDA',0,2),('MERGULHO',26,'COMBO_LEVE',37,2),('MERGULHO',26,'COMBO_LEVE',0,1),('LANCADOR',34,'QUEDA',0,1),('AEREO_1',25,'QUEDA',0,1),('AEREO_2',28,'QUEDA',0,1),('QUEDA',36,'GUARDA',0,2),('PESADO',36,'COMBO_LEVE',0,1),('ESQUIVA',12,'COMBO_LEVE',0,1),('ESQUIVA',12,'PESADO',0,1),('CORRIDA',10,'COMBO_LEVE',0,1),('CORRIDA',10,'PESADO',0,1),('CORRIDA',10,'LANCADOR',0,1)]
V=['COMBO_LEVE','PESADO','CARGA','LANCADOR','AEREO_1','AEREO_2','MERGULHO','QUEDA']; W={}
for e in E:
    A,B=L[e[0]][e[1],a],L[e[2]][e[3],a]; W[e]=(ang(A,B),ang(A@t,B))
best=min((sum(W[e][((e[0] in s)+(e[2] in s))%2]**2*e[4] for e in E),s) for k in range(9) for s in itertools.combinations(V,k))
for e in E: print('EMENDA',e[:4],'antes %.0f depois %.0f'%(W[e][0],W[e][((e[0] in best[1])+(e[2] in best[1]))%2]))
json.dump(list(best[1]),open(D+'/vira.json','w')); print('VIRA',best[1])
