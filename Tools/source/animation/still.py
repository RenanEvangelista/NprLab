import numpy as np,json,os; D=os.path.dirname(os.path.abspath(__file__)); N=json.load(open(D+'/rest.json'))['bones']; F=np.load(D+'/sol60.npz')['full']; n=156
J=['Hips','Spine2','Head','RightHand','LeftHand']; V=np.array([np.linalg.norm(np.diff(F[:n+1,N.index('mixamorig:'+j),:3,3],axis=0),axis=1)*60 for j in J]); m=V.max(0)
print('PARADO vel max do corpo por quadro, de 90 a 155:',' '.join(f'{i}:{m[i]:.2f}' for i in range(90,156,3)))
for lim in (.05,.1,.2):
    b=c=0
    for x in m: c=c+1 if x<lim else 0; b=max(b,c)
    print('PARADO maior trecho com tudo abaixo de',lim,'m/s:',b,'quadros')