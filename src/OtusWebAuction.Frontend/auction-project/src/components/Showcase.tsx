import Card from 'react-bootstrap/Card';
import {useState, useEffect} from "react";
import {apiFetch, apiUrl} from "../api.ts";
import {Pagination} from "react-bootstrap";
import {Link} from "react-router";

interface  LotShowcaseDto {
    id: number
    name: string,
    sellerName: string,
    currentBet: number | null,
    description: string,
    coverImageUrl: string | null,
}

interface  LotsShowcaseState{
    page: number;
    pageSize: number;
    error: string | null;
}

interface LotShowCaseResponce{
    lots: LotShowcaseDto[],
    totalCount: number,
}

const betFormat = new Intl.NumberFormat('ru-RU', {
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
});

function formatBet(value: number | null): string {
    return `${betFormat.format(value ?? 0)}\u00a0₽`;
}

function  Showcase()
{
    const [page, setPageState] =useState<LotsShowcaseState>({
        page: 1,
        pageSize: 10,
        error: null,
    })
    const [items, setItems] = useState<LotShowCaseResponce>(
        {
            lots: [],
            totalCount: 0,
        }
    );
    const [loading, setLoading] = useState<boolean>(false);

    // Хук useEffect с пустым массивом зависимостей
    // Это гарантирует, что запрос выполнится только один раз — при первом монтировании
    useEffect(() => {
        const pageNumber = page.page;
        const pageSize = page.pageSize;

        async function fetchData() {
            try {
                setLoading(true);
                const query = new URLSearchParams({
                    page: String(pageNumber),
                    pageSize: String(pageSize),
                });

                const response = await apiFetch(`/Lot/GetLotsShowcase?${query}`);
                if (response.ok) {
                    const data: LotShowCaseResponce = await response.json();
                    setItems(data);
                }
            } catch (error) {
                const message = error instanceof Error ? error.message : 'Сервер недоступен';
                setPageState(prev => ({ ...prev, error: message }));
            } finally {
                setLoading(false);
            }
        }
        void fetchData();

    }, [page.page, page.pageSize]);

    return (
        <section>
            {loading && <p className="lot-status">Загрузка...</p>}
            {page.error !== null && <p className="lot-status">{page.error}</p>}
            {!loading && page.error === null && items.totalCount === 0 && <p className="lot-status">Лотов нет</p>}

            <div className="lot-grid">
                {items.lots.map(lot => (
                    <Card key={lot.id} className="lot-card" as={Link} to={`/Lot/${lot.id}`}>
                        <div className="lot-media">
                            {lot.coverImageUrl !== null && (
                                <img src={apiUrl(lot.coverImageUrl)} alt={lot.name} />
                            )}
                        </div>
                        <Card.Body>
                            <div className="lot-bid">{formatBet(lot.currentBet)}</div>
                            <Card.Title>{lot.name}</Card.Title>
                            <div className="lot-seller">{lot.sellerName}</div>
                            <Card.Text className="lot-desc">{lot.description}</Card.Text>
                        </Card.Body>
                    </Card>
                ))}
            </div>

            <Pagination className="lot-pages">
                <Pagination.Prev
                    disabled={page.page <= 1 || loading}
                    onClick={() => setPageState(prev => ({ ...prev, page: page.page - 1}))}
                />
                <Pagination.Item active>{page.page}</Pagination.Item>
                <Pagination.Next
                    disabled={loading ||  page.page * page.pageSize >= items.totalCount}
                    onClick={() => setPageState(prev => ({ ...prev, page: page.page + 1}))}
                />
            </Pagination>
        </section>
    );
}

export default Showcase;