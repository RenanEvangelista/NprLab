"""The wide one-hand combo, but the left hand reaches the shaft for the last blow only."""
from keys_vid1 import *
C=copy.deepcopy(C)
def mid(c,n,a,b,ks): C[c][n]=sorted([k for k in C[c][n] if not a<=k[0]<=b]+ks)
C['braco']['solta']=[(0,1),(82.4,1),(86.6,0),(95,0),(99.5,1),(117,1)]
mid('machado','escorrega',84,103,[(83,-.24),(87,-.22),(90,-.27),(95,-.26),(101,-.30)]); mid('maos','raio',84,95,[(86,.52),(90,.57),(94,.55)])
mid('esq','arco',80,99,[(80,-4,40),(84,-24,50),(88,-20,10),(92,-10,-20),(98,90,-10)])
